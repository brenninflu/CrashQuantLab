using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CrashQuantLab.BankManager;

public class BankManager
{
    public double Balance          { get; private set; }
    public double InitialBalance   { get; private set; }
    public double BaseStake        { get; private set; }
    public double CurrentStake     { get; private set; }

    public int ConsecutiveLosses   { get; private set; }
    public int ConsecutiveWins     { get; private set; }
    public int TotalRounds         { get; private set; }
    public int WinRounds           { get; private set; }

    public double SessionProfit    => Balance - InitialBalance;
    public double WinRate          => TotalRounds > 0 ? (WinRounds / (double)TotalRounds) * 100 : 0;
    public double DrawdownPct      => InitialBalance > 0 ? ((InitialBalance - Balance) / InitialBalance) * 100 : 0;

    public bool SessionSafe        => DrawdownPct < 30;
    public bool ShouldStopSession  => DrawdownPct >= 30 || ConsecutiveLosses >= 6;

    private double _peakBalance;

    public BankManager(double initialBalance, double baseStake)
    {
        Balance         = initialBalance;
        InitialBalance  = initialBalance;
        BaseStake       = baseStake;
        CurrentStake    = baseStake;
        _peakBalance    = initialBalance;
    }

    public void UpdateBaseStake(double newStake)
    {
        BaseStake    = Math.Max(0.01, newStake);
        CurrentStake = GetRecommendedStake();
    }

    public void UpdateBalance(double newBalance)
    {
        Balance      = Math.Max(0, newBalance);
        _peakBalance = Math.Max(_peakBalance, Balance);
    }

    public double GetRecommendedStake()
    {
        if (ShouldStopSession) return 0;

        double stake = BaseStake;

        if      (ConsecutiveLosses >= 5) stake = BaseStake * 0.20;
        else if (ConsecutiveLosses >= 4) stake = BaseStake * 0.35;
        else if (ConsecutiveLosses >= 3) stake = BaseStake * 0.50;
        else if (ConsecutiveLosses >= 2) stake = BaseStake * 0.70;
        else if (ConsecutiveLosses >= 1) stake = BaseStake * 0.85;

        if      (ConsecutiveWins >= 5) stake = BaseStake * 1.20;
        else if (ConsecutiveWins >= 3) stake = BaseStake * 1.10;

        double maxAllowed = Balance * 0.08;
        return Math.Round(Math.Min(stake, maxAllowed), 2);
    }

    public void RecordWin(double stake, double cashoutMultiplier)
    {
        double profit = stake * (cashoutMultiplier - 1.0);
        Balance         += profit;
        _peakBalance     = Math.Max(_peakBalance, Balance);
        ConsecutiveWins++;
        ConsecutiveLosses = 0;
        TotalRounds++;
        WinRounds++;
        CurrentStake = GetRecommendedStake();
    }

    public void RecordLoss(double stake)
    {
        Balance           -= stake;
        ConsecutiveLosses++;
        ConsecutiveWins    = 0;
        TotalRounds++;
        CurrentStake = GetRecommendedStake();
    }

    public string GetProtectionStatus()
    {
        if (ShouldStopSession)       return "PARAR SESSAO";
        if (ConsecutiveLosses >= 4)  return "RISCO ALTO";
        if (ConsecutiveLosses >= 2)  return "CAUTELA";
        if (ConsecutiveWins >= 3)    return "MOMENTO BOM";
        return "NORMAL";
    }

    public string GetStatusSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Banca:  R$ {Balance:F2}");
        sb.AppendLine($"Stake:  R$ {GetRecommendedStake():F2}");
        sb.AppendLine($"Sessao: {(SessionProfit >= 0 ? "+" : "")}{SessionProfit:F2}");
        sb.AppendLine($"Win:    {WinRate:F1}%  ({WinRounds}/{TotalRounds})");
        if (ConsecutiveLosses > 0)
            sb.AppendLine($"Perdas: {ConsecutiveLosses} seguidas");
        if (DrawdownPct > 10)
            sb.AppendLine($"Drawdown: -{DrawdownPct:F1}%");
        return sb.ToString();
    }
}
