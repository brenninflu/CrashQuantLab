using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.AI;

public enum PatternType { LOW_PATTERN, MID_PATTERN, HIGH_PATTERN, MIXED_PATTERN }

public class PatternSequence
{
    public List<double> Sequence     { get; set; } = new();
    public List<double> NextCrashes  { get; set; } = new();
    public int          Occurrences  { get; set; } = 0;
    public DateTime     LastSeenTime { get; set; } = DateTime.Now;

    public double AvgNextCrash => NextCrashes.Count > 0 ? NextCrashes.Average() : 0;
    public double NextCrashStdDev
    {
        get
        {
            if (NextCrashes.Count < 2) return 0;
            double avg = AvgNextCrash;
            return Math.Sqrt(NextCrashes.Average(v => Math.Pow(v - avg, 2)));
        }
    }

    public PatternType Type
    {
        get
        {
            if (NextCrashes.Count == 0) return PatternType.MIXED_PATTERN;
            double pctLow  = NextCrashes.Count(v => v < 2.0)  / (double)NextCrashes.Count;
            double pctHigh = NextCrashes.Count(v => v >= 5.0) / (double)NextCrashes.Count;
            double stdDev  = NextCrashStdDev;

            if (stdDev > 3.0 && pctLow > 0.2 && pctHigh > 0.2) return PatternType.MIXED_PATTERN;
            if (pctLow  >= 0.65) return PatternType.LOW_PATTERN;
            if (pctHigh >= 0.40) return PatternType.HIGH_PATTERN;
            return PatternType.MID_PATTERN;
        }
    }

    public double ChanceLow  => NextCrashes.Count > 0 ? NextCrashes.Count(v => v <  2.0) / (double)NextCrashes.Count * 100 : 0;
    public double ChanceMid  => NextCrashes.Count > 0 ? NextCrashes.Count(v => v >= 2.0 && v < 5.0) / (double)NextCrashes.Count * 100 : 0;
    public double ChanceHigh => NextCrashes.Count > 0 ? NextCrashes.Count(v => v >= 5.0) / (double)NextCrashes.Count * 100 : 0;
}

public class PatternLookupResult
{
    public bool           Found       { get; set; }
    public PatternSequence? Pattern   { get; set; }
    public double         ChanceLow   { get; set; }
    public double         ChanceMid   { get; set; }
    public double         ChanceHigh  { get; set; }
    public int            SampleSize  { get; set; }
    public string         Label       { get; set; } = "";
}

public class PatternMemory
{
    private readonly Dictionary<string, PatternSequence> _bank = new();
    private static readonly int[] _lengths = { 3, 4, 5, 6, 7 };

    public int TotalPatterns => _bank.Count;

    public void Learn(List<double> crashes)
    {
        if (crashes.Count < 4) return;

        foreach (int len in _lengths)
        {
            if (crashes.Count < len + 1) continue;

            for (int i = crashes.Count - len - 1; i >= Math.Max(0, crashes.Count - len - 5); i--)
            {
                var seq  = crashes.Skip(i).Take(len).ToList();
                double next = crashes[i + len];
                RegisterPattern(seq, next);
            }
        }
    }

    public void AddCrash(List<double> crashes)
    {
        if (crashes.Count < 4) return;

        foreach (int len in _lengths)
        {
            if (crashes.Count < len + 1) continue;

            var seq  = crashes.TakeLast(len + 1).Take(len).ToList();
            double next = crashes.Last();
            RegisterPattern(seq, next);
        }
    }

    private void RegisterPattern(List<double> seq, double next)
    {
        string key = MakeKey(seq);

        if (!_bank.TryGetValue(key, out var ps))
        {
            ps = new PatternSequence { Sequence = new List<double>(seq) };
            _bank[key] = ps;
        }

        ps.Occurrences++;
        ps.NextCrashes.Add(next);
        ps.LastSeenTime = DateTime.Now;

        if (ps.NextCrashes.Count > 200)
            ps.NextCrashes.RemoveAt(0);
    }

    public PatternLookupResult Lookup(List<double> recentCrashes)
    {
        PatternSequence? best = null;
        int bestLen = 0;

        foreach (int len in _lengths.OrderByDescending(l => l))
        {
            if (recentCrashes.Count < len) continue;

            var tail = recentCrashes.TakeLast(len).ToList();
            string key = MakeKey(tail);

            if (_bank.TryGetValue(key, out var ps) && ps.Occurrences >= 2)
            {
                if (ps.Occurrences > (best?.Occurrences ?? 0) || len > bestLen)
                {
                    best    = ps;
                    bestLen = len;
                }
            }
        }

        if (best == null)
            return new PatternLookupResult { Found = false };

        return new PatternLookupResult
        {
            Found      = true,
            Pattern    = best,
            ChanceLow  = best.ChanceLow,
            ChanceMid  = best.ChanceMid,
            ChanceHigh = best.ChanceHigh,
            SampleSize = best.Occurrences,
            Label      = $"[{bestLen}] {best.Type} x{best.Occurrences} avg:{best.AvgNextCrash:F2}"
        };
    }

    public List<PatternSequence> GetTopPatterns(int count = 5)
    {
        return _bank.Values
            .Where(p => p.Occurrences >= 3)
            .OrderByDescending(p => p.Occurrences)
            .Take(count)
            .ToList();
    }

    private static string MakeKey(List<double> seq)
    {
        return string.Join("|", seq.Select(v => Math.Round(v, 1).ToString("F1")));
    }
}
