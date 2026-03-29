using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CrashQuantLab.AI;

public class PatternDecision
{
    public double ChanceLow    { get; set; }
    public double ChanceMid    { get; set; }
    public double ChanceHigh   { get; set; }
    public double FinalScore   { get; set; }
    public bool   ShouldEnter  { get; set; }
    public string Reasoning    { get; set; } = "";
    public string RegimeSummary{ get; set; } = "";
    public bool   RecentShift  { get; set; }
}

public class PatternIntelligence
{
    private readonly PatternMemory       _memory  = new();
    private readonly RegimeShiftDetector _regime  = new();

    public RegimeShiftDetector Regime => _regime;
    public PatternMemory       Memory => _memory;

    public PatternIntelligence()
    {
        _regime.OnShiftDetected += (prev, curr) => { };
    }

    public void AddCrash(List<double> crashes)
    {
        if (crashes.Count < 4) return;
        _memory.AddCrash(crashes);
        _regime.Update(crashes);
    }

    public void BootstrapHistory(List<double> crashes)
    {
        _memory.Learn(crashes);
        if (crashes.Count >= 10)
            _regime.Update(crashes);
    }

    public PatternDecision Evaluate(List<double> crashes, double aiHistoricProb, double aiConfidence)
    {
        var lookup   = _memory.Lookup(crashes);
        var regime   = _regime.CurrentRegime;
        double weight = _regime.GetPatternWeight();

        double patternLow, patternMid, patternHigh;

        if (lookup.Found && lookup.SampleSize >= 3)
        {
            patternLow  = lookup.ChanceLow;
            patternMid  = lookup.ChanceMid;
            patternHigh = lookup.ChanceHigh;
        }
        else
        {
            patternLow  = regime.PctLow;
            patternMid  = regime.PctMid;
            patternHigh = regime.PctHigh;
        }

        double histLow  = 100 - aiHistoricProb;
        double histMid  = aiHistoricProb * 0.65;
        double histHigh = aiHistoricProb * 0.35;

        double regimeMult = regime.Type switch
        {
            RegimeType.LOW     => 1.30,
            RegimeType.HIGH    => 0.75,
            RegimeType.CHAOTIC => 1.15,
            _                  => 1.00
        };

        double blendFactor = lookup.Found ? weight : weight * 0.60;

        double finalLow  = (patternLow  * blendFactor + histLow  * (1 - blendFactor)) * (regime.Type == RegimeType.LOW ? regimeMult : 1.0);
        double finalMid  =  patternMid  * blendFactor + histMid  * (1 - blendFactor);
        double finalHigh = (patternHigh * blendFactor + histHigh * (1 - blendFactor)) / (regime.Type == RegimeType.HIGH ? (1 / regimeMult) : 1.0);

        double total = finalLow + finalMid + finalHigh;
        if (total > 0) { finalLow /= total / 100; finalMid /= total / 100; finalHigh /= total / 100; }

        double confBase   = aiConfidence;
        if (_regime.ShiftAge > 0) confBase *= 0.70;

        double aboveScore  = finalMid + finalHigh;
        double finalScore  = (aboveScore * 0.50) + (confBase * 0.30) + (finalHigh * 0.20);
        finalScore         = Math.Min(100, Math.Max(0, finalScore));

        bool shouldEnter = finalScore >= 45 && !(_regime.ShiftAge > 6 && finalLow > 55);

        var sb = new StringBuilder();
        sb.AppendLine($"Padrao: {(lookup.Found ? lookup.Label : "fallback global")}");
        sb.AppendLine($"  <2x:{finalLow:F1}%  2-5x:{finalMid:F1}%  >5x:{finalHigh:F1}%");
        sb.AppendLine(_regime.GetRegimeSummary());
        sb.AppendLine($"Score final: {finalScore:F1}  Entrada: {(shouldEnter ? "SIM" : "NAO")}");

        return new PatternDecision
        {
            ChanceLow     = Math.Round(finalLow,  1),
            ChanceMid     = Math.Round(finalMid,  1),
            ChanceHigh    = Math.Round(finalHigh, 1),
            FinalScore    = Math.Round(finalScore, 1),
            ShouldEnter   = shouldEnter,
            Reasoning     = sb.ToString(),
            RegimeSummary = _regime.GetRegimeSummary(),
            RecentShift   = _regime.ShiftAge > 0
        };
    }

    public string GetFullReport(List<double> crashes)
    {
        var top = _memory.GetTopPatterns(4);
        var sb  = new StringBuilder();

        sb.AppendLine("╔══════════════════════════════════╗");
        sb.AppendLine("║     INTELIGENCIA DE PADROES      ║");
        sb.AppendLine("╚══════════════════════════════════╝");
        sb.AppendLine(_regime.GetRegimeSummary());
        sb.AppendLine($"Banco: {_memory.TotalPatterns} padroes");
        sb.AppendLine("");

        if (top.Count > 0)
        {
            sb.AppendLine("Top padroes:");
            foreach (var p in top)
            {
                string seqStr = string.Join("→", p.Sequence.Select(v => v.ToString("F2")));
                sb.AppendLine($"  [{p.Type}] {seqStr}");
                sb.AppendLine($"   x{p.Occurrences} avg:{p.AvgNextCrash:F2} <2x:{p.ChanceLow:F0}% >5x:{p.ChanceHigh:F0}%");
            }
        }

        var lookup = _memory.Lookup(crashes);
        if (lookup.Found)
        {
            sb.AppendLine("");
            sb.AppendLine($"Padrao ativo: {lookup.Label}");
            sb.AppendLine($"  Prox. provavel: <2x={lookup.ChanceLow:F0}% 2-5x={lookup.ChanceMid:F0}% >5x={lookup.ChanceHigh:F0}%");
        }

        return sb.ToString();
    }
}
