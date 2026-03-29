using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.BankManager;

public enum CashoutDecision { Hold, CashoutSoon, CashoutNow, DontEnter }
public enum OutcomeType     { Success, LateCashout, EarlyCashout, Skipped }

public class CashoutOutcome
{
    public OutcomeType Type            { get; set; }
    public double      MultiplierExit  { get; set; }
    public double      CrashMultiplier { get; set; }
    public double      Profit          { get; set; }
}

public class AutoCashoutController
{
    private double _riskThreshold     = 62.0;
    private double _minEntryConfidence = 38.0;

    private readonly List<CashoutOutcome> _outcomes = new();

    public double RiskThreshold      => _riskThreshold;
    public double EntryConfidence    { get; private set; }
    public double InRoundConfidence  { get; private set; }

    public double CalcEntryConfidence(List<double> crashes, double targetMultiplier)
    {
        if (crashes.Count < 8) { EntryConfidence = 25; return 25; }

        var recent = crashes.TakeLast(20).ToList();
        double probAbove = recent.Count(c => c >= targetMultiplier) / (double)recent.Count * 100;

        double momentum = 0;
        if (crashes.Count >= 10)
        {
            double last5  = crashes.TakeLast(5).Average();
            double prev5  = crashes.TakeLast(10).Take(5).Average();
            if (prev5 > 0) momentum = ((last5 - prev5) / prev5) * 40;
        }

        int lowStreak = 0;
        foreach (var c in crashes.TakeLast(4).Reverse())
        {
            if (c < 1.5) lowStreak++;
            else break;
        }
        double streakPenalty = lowStreak * 8.0;

        EntryConfidence = Math.Min(100, Math.Max(0, probAbove + momentum - streakPenalty));
        return EntryConfidence;
    }

    public bool ShouldEnter(double confidence) => confidence >= _minEntryConfidence;

    public CashoutDecision Evaluate(double currentRisk, double multiplier,
                                    double entryMultiplier, bool inBet)
    {
        if (!inBet) return CashoutDecision.Hold;

        InRoundConfidence = Math.Max(0, 100 - currentRisk);

        if (currentRisk >= 88) return CashoutDecision.CashoutNow;

        double profitPct = entryMultiplier > 0
            ? ((multiplier - entryMultiplier) / entryMultiplier) * 100
            : 0;

        if (currentRisk >= _riskThreshold)
        {
            if (profitPct >= 0)   return CashoutDecision.CashoutNow;
            if (currentRisk >= _riskThreshold + 12) return CashoutDecision.CashoutNow;
        }

        if (currentRisk >= _riskThreshold - 12) return CashoutDecision.CashoutSoon;

        return CashoutDecision.Hold;
    }

    public void RecordOutcome(CashoutOutcome outcome)
    {
        _outcomes.Add(outcome);
        if (_outcomes.Count > 60) _outcomes.RemoveAt(0);
        Adapt();
    }

    private void Adapt()
    {
        if (_outcomes.Count < 12) return;

        var recent      = _outcomes.TakeLast(12).ToList();
        int late        = recent.Count(o => o.Type == OutcomeType.LateCashout);
        int early       = recent.Count(o => o.Type == OutcomeType.EarlyCashout);
        int success     = recent.Count(o => o.Type == OutcomeType.Success);

        if (late >= 4)
            _riskThreshold = Math.Max(38, _riskThreshold - 4);
        else if (early >= 6 && success >= 3)
            _riskThreshold = Math.Min(80, _riskThreshold + 3);
    }

    public string GetAdaptStats()
    {
        if (_outcomes.Count < 5) return "Aprendendo...";

        var r       = _outcomes.TakeLast(20).ToList();
        int success = r.Count(o => o.Type == OutcomeType.Success);
        int late    = r.Count(o => o.Type == OutcomeType.LateCashout);
        int early   = r.Count(o => o.Type == OutcomeType.EarlyCashout);

        return $"Limiar:{_riskThreshold:F0}% | OK:{success} Tarde:{late} Cedo:{early}";
    }
}
