using System;
using System.Collections.Generic;
using System.Linq;
 
namespace CrashQuantLab.AI;
 
/// <summary>
/// Camada de validação/IA exclusiva do Crash Detector.
/// Objetivo: confirmar o valor final do crash com múltiplas leituras consistentes,
/// filtrando ruído/ghost e gerando um score de confiança antes de registrar no histórico oficial.
/// </summary>
public class CrashFinalAI
{
    private readonly List<(double v, DateTime t)> _candidates = new();
    private DateTime _lastFinalizedAt = DateTime.MinValue;
    private bool _locked;
 
    public void ResetForNewRound()
    {
        _candidates.Clear();
        _locked = false;
    }
 
    public void Observe(double value, DateTime now)
    {
        if (_locked) return;
        _candidates.Add((value, now));
        if (_candidates.Count > 20)
            _candidates.RemoveAt(0);
    }
 
    public CrashFinalResult TryFinalize(
        DateTime now,
        bool roundInProgress,
        bool audioCrashDetected,
        double lastMultiplierBeforeCrash,
        IReadOnlyList<double> officialCrashHistory)
    {
        if (_locked)
            return CrashFinalResult.Reject("Locked", 0);
 
        if ((now - _lastFinalizedAt).TotalSeconds < 2)
            return CrashFinalResult.Reject("Cooldown", 0);
 
        var window = _candidates.Where(c => (now - c.t).TotalMilliseconds <= 1400).Select(c => c.v).ToList();
        if (window.Count == 0)
            return CrashFinalResult.Reject("No candidates", 0);
 
        double eps = 0.05;
        var clusters = BuildClusters(window, eps);
        var best = clusters.OrderByDescending(c => c.Count).First();
 
        int required = audioCrashDetected ? 2 : 3;
        if (best.Count < required)
            return CrashFinalResult.Reject("Not enough consistent reads", ConfidenceFor(best, lastMultiplierBeforeCrash, officialCrashHistory, audioCrashDetected));
 
        double value = Median(best);
        value = Math.Round(value, 2);
 
        if (value < 1.00 || value > 100.00)
            return CrashFinalResult.Reject("Out of range", 0);
 
        if (IsDuplicate(value, officialCrashHistory))
            return CrashFinalResult.Reject("Duplicate", 0);
 
        if (LooksGhost(value, lastMultiplierBeforeCrash))
            return CrashFinalResult.Reject("Ghost vs last multiplier", 0.10);
 
        if (IsExtremeOutlier(value, officialCrashHistory) && best.Count < 3)
            return CrashFinalResult.Reject("Outlier without support", 0.25);
 
        double confidence = ConfidenceFor(best, lastMultiplierBeforeCrash, officialCrashHistory, audioCrashDetected);
        if (confidence < 0.70)
            return CrashFinalResult.Reject("Low confidence", confidence);
 
        _locked = true;
        _lastFinalizedAt = now;
 
        return CrashFinalResult.Accept(value, confidence, $"Cluster={best.Count} Spread={best.Max()-best.Min():F2}");
    }
 
    private static List<List<double>> BuildClusters(List<double> values, double eps)
    {
        var sorted = values.OrderBy(v => v).ToList();
        var clusters = new List<List<double>>();
        var current = new List<double>();
 
        for (int i = 0; i < sorted.Count; i++)
        {
            if (current.Count == 0)
            {
                current.Add(sorted[i]);
                continue;
            }
 
            if (Math.Abs(sorted[i] - current[^1]) <= eps)
            {
                current.Add(sorted[i]);
            }
            else
            {
                clusters.Add(current);
                current = new List<double> { sorted[i] };
            }
        }
 
        if (current.Count > 0)
            clusters.Add(current);
 
        return clusters;
    }
 
    private static double Median(List<double> values)
    {
        var s = values.OrderBy(v => v).ToList();
        int n = s.Count;
        if (n == 0) return 0;
        if (n % 2 == 1) return s[n / 2];
        return (s[n / 2 - 1] + s[n / 2]) / 2.0;
    }
 
    private static bool IsDuplicate(double value, IReadOnlyList<double> history)
    {
        if (history == null || history.Count == 0) return false;
        return history.TakeLast(Math.Min(5, history.Count)).Any(v => Math.Abs(v - value) < 0.02);
    }
 
    private static bool LooksGhost(double value, double lastMultiplierBeforeCrash)
    {
        return false;
    }
 
    private static bool IsExtremeOutlier(double value, IReadOnlyList<double> history)
    {
        if (history == null || history.Count < 15) return false;
        var recent = history.TakeLast(Math.Min(30, history.Count)).ToList();
        double mean = recent.Average();
        double std = Math.Sqrt(recent.Select(v => Math.Pow(v - mean, 2)).Average());
        if (std < 0.0001) return false;
        double z = Math.Abs(value - mean) / std;
        return z >= 3.5;
    }
 
    private static double ConfidenceFor(List<double> cluster, double lastMultiplierBeforeCrash, IReadOnlyList<double> history, bool audioCrashDetected)
    {
        if (cluster.Count == 0) return 0;
 
        double spread = cluster.Max() - cluster.Min();
        double spreadScore = Math.Max(0.0, Math.Min(1.0, 1.0 - (spread / 0.10)));
 
        double countScore = Math.Min(1.0, cluster.Count / (audioCrashDetected ? 2.0 : 3.0));
 
        double value = Median(cluster);
        double proximityScore = 0.5;
        if (lastMultiplierBeforeCrash > 1.1)
        {
            double ratio = value / lastMultiplierBeforeCrash;
            if (ratio < 0.50 || ratio > 2.00)
            {
                proximityScore = 0.5;
            }
            else if (ratio >= 0.85 && ratio <= 1.15) proximityScore = 1.0;
            else if (ratio >= 0.70 && ratio <= 1.30) proximityScore = 0.7;
            else proximityScore = 0.45;
        }
 
        double outlierPenalty = IsExtremeOutlier(value, history) ? 0.25 : 0.0;
 
        double conf =
            (countScore * 0.50) +
            (spreadScore * 0.25) +
            (proximityScore * 0.25) -
            outlierPenalty;
 
        return Math.Max(0.0, Math.Min(1.0, conf));
    }
}
 
public readonly struct CrashFinalResult
{
    public bool ShouldSave { get; }
    public double Value { get; }
    public double Confidence { get; }
    public string Reason { get; }
 
    private CrashFinalResult(bool shouldSave, double value, double confidence, string reason)
    {
        ShouldSave = shouldSave;
        Value = value;
        Confidence = confidence;
        Reason = reason;
    }
 
    public static CrashFinalResult Accept(double value, double confidence, string reason) =>
        new(true, value, confidence, reason);
 
    public static CrashFinalResult Reject(string reason, double confidence) =>
        new(false, 0, confidence, reason);
}
