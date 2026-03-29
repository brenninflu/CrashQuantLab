using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.BankManager;

public class RealTimeRiskEngine
{
    private readonly List<(double mult, DateTime time)> _window = new();
    private DateTime _roundStart = DateTime.Now;

    public double CurrentRisk { get; private set; } = 0;
    public double VelocityRisk { get; private set; } = 0;
    public double HistoryRisk { get; private set; } = 0;
    public double LevelRisk { get; private set; } = 0;
    public double DurationRisk { get; private set; } = 0;
    public string RiskReason { get; private set; } = "";

    public void StartRound()
    {
        _window.Clear();
        _roundStart = DateTime.Now;
        CurrentRisk = 0;
        RiskReason = "";
    }

    public double Update(double multiplier, List<double> recentCrashes)
    {
        _window.Add((multiplier, DateTime.Now));
        if (_window.Count > 30) _window.RemoveAt(0);

        VelocityRisk  = CalcVelocityRisk();
        HistoryRisk   = CalcHistoryRisk(recentCrashes, multiplier);
        LevelRisk     = CalcLevelRisk(multiplier);
        DurationRisk  = CalcDurationRisk(multiplier);

        double raw = (VelocityRisk  * 0.30)
                   + (HistoryRisk   * 0.35)
                   + (LevelRisk     * 0.20)
                   + (DurationRisk  * 0.15);

        CurrentRisk = Math.Min(100, Math.Max(0, raw));

        var parts = new List<string>();
        if (VelocityRisk  > 55) parts.Add($"Veloc:{VelocityRisk:F0}");
        if (HistoryRisk   > 55) parts.Add($"Hist:{HistoryRisk:F0}");
        if (LevelRisk     > 60) parts.Add($"Nível:{LevelRisk:F0}");
        if (DurationRisk  > 60) parts.Add($"Dur:{DurationRisk:F0}");
        RiskReason = parts.Count > 0 ? string.Join(" | ", parts) : "Baixo risco";

        return CurrentRisk;
    }

    private double CalcVelocityRisk()
    {
        if (_window.Count < 8) return 20;

        var pts = _window;
        var recent = pts.TakeLast(4).ToList();
        var older  = pts.SkipLast(4).TakeLast(4).ToList();

        if (older.Count < 2 || recent.Count < 2) return 20;

        double rDt = Math.Max(0.001, (recent.Last().time - recent.First().time).TotalSeconds);
        double oDt = Math.Max(0.001, (older.Last().time  - older.First().time).TotalSeconds);

        double rVel = (recent.Last().mult - recent.First().mult) / rDt;
        double oVel = (older.Last().mult  - older.First().mult)  / oDt;

        if (oVel <= 0.01) return 25;

        double decel = (oVel - rVel) / oVel;

        if (decel > 0.60) return 95;
        if (decel > 0.40) return 75;
        if (decel > 0.20) return 50;
        if (decel > 0.05) return 30;
        if (decel < -0.20) return 8;
        return 18;
    }

    private double CalcHistoryRisk(List<double> crashes, double currentMult)
    {
        if (crashes.Count < 5) return 30;

        var recent = crashes.TakeLast(15).ToList();

        double pctBelow = recent.Count(c => c < currentMult) / (double)recent.Count;
        double statRisk = pctBelow * 100;

        double avg = recent.Average();
        if (avg < 1.8) statRisk = Math.Min(100, statRisk + 20);
        if (avg > 3.5) statRisk = Math.Max(0,   statRisk - 10);

        int lowStreak = 0;
        foreach (var c in crashes.TakeLast(5).Reverse())
        {
            if (c < 2.0) lowStreak++;
            else break;
        }
        if (lowStreak >= 3) statRisk = Math.Min(100, statRisk + 15);

        return statRisk;
    }

    private double CalcDurationRisk(double multiplier)
    {
        double lambda = 0.55;
        double hazard = 1.0 - Math.Exp(-lambda * (multiplier - 1.0));
        return hazard * 100;
    }

    private double CalcLevelRisk(double multiplier)
    {
        if (multiplier < 1.5)  return 10;
        if (multiplier < 2.0)  return 28;
        if (multiplier < 3.0)  return 48;
        if (multiplier < 5.0)  return 68;
        if (multiplier < 10.0) return 82;
        return 92;
    }
}
