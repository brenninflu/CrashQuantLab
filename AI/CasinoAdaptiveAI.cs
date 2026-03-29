using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CrashQuantLab.AI;

public class CasinoDecision
{
    public double ChanceLow    { get; set; }
    public double ChanceMid    { get; set; }
    public double ChanceHigh   { get; set; }
    public double Confidence   { get; set; }
    public bool   ShouldEnter  { get; set; }
    public string Regime       { get; set; } = "";
    public string PatternLabel { get; set; } = "";
    public string FullLog      { get; set; } = "";
}

public class CasinoAdaptiveAI
{
    private readonly PatternMemory       _patterns  = new();
    private readonly RegimeShiftDetector _regime    = new();
    private readonly DynamicConfidence   _confidence = new();

    private double _wHist    = 0.33;
    private double _wPattern = 0.34;
    private double _wRegime  = 0.33;

    private CasinoDecision? _lastDecision = null;
    private readonly List<double> _weightAdjustLog = new();

    public DynamicConfidence   Confidence => _confidence;
    public RegimeShiftDetector Regime     => _regime;
    public PatternMemory       Patterns   => _patterns;

    public void Bootstrap(List<double> crashes)
    {
        _patterns.Learn(crashes);
        if (crashes.Count >= 10)
            _regime.Update(crashes);
    }

    public void AddCrash(double crashValue, List<double> allCrashes)
    {
        if (_lastDecision != null)
        {
            bool wasCorrect = EvaluatePrediction(crashValue, _lastDecision);
            _confidence.Record(wasCorrect);
            AdjustWeights(wasCorrect);
        }

        _patterns.AddCrash(allCrashes);
        _regime.Update(allCrashes);
    }

    public CasinoDecision Evaluate(List<double> crashes)
    {
        var sb = new StringBuilder();

        // 1. Probabilidade Histórica Global
        double histLow = 50, histMid = 30, histHigh = 20;
        if (crashes.Count >= 10)
        {
            int total = Math.Min(50, crashes.Count);
            histLow  = crashes.TakeLast(total).Count(v => v < 2.0)                / (double)total * 100;
            histMid  = crashes.TakeLast(total).Count(v => v >= 2.0 && v < 5.0)    / (double)total * 100;
            histHigh = crashes.TakeLast(total).Count(v => v >= 5.0)               / (double)total * 100;
        }

        // 2. Padrões de Sequência (Módulo 2)
        var lookup = _patterns.Lookup(crashes);
        double patLow, patMid, patHigh;
        string patLabel;

        if (lookup.Found && lookup.SampleSize >= 2)
        {
            patLow   = lookup.ChanceLow;
            patMid   = lookup.ChanceMid;
            patHigh  = lookup.ChanceHigh;
            patLabel = lookup.Label;
        }
        else
        {
            patLow   = histLow;
            patMid   = histMid;
            patHigh  = histHigh;
            patLabel = "Sem padrão similar";
        }

        // 3. Regime Atual (Módulo 3)
        var regime = _regime.CurrentRegime;
        double regLow  = regime.PctLow;
        double regMid  = regime.PctMid;
        double regHigh = regime.PctHigh;

        // Pesos dinâmicos iniciais
        double wH = _wHist;
        double wP = _wPattern;
        double wR = _wRegime;

        // Ajuste por mudança de regime
        if (_regime.ShiftAge > 0)
        {
            wP *= 0.50; // Menos confiança em padrões antigos
            wR *= 1.50; // Mais foco no regime novo
            double total = wH + wP + wR;
            wH /= total; wP /= total; wR /= total;
        }

        // 4. COMBINAÇÃO FINAL (Lógica solicitada)
        double finalLow  = (histLow  * wH) + (patLow  * wP) + (regLow  * wR);
        double finalMid  = (histMid  * wH) + (patMid  * wP) + (regMid  * wR);
        double finalHigh = (histHigh * wH) + (patHigh * wP) + (regHigh * wR);

        // Normalizar
        double sum = finalLow + finalMid + finalHigh;
        if (sum > 0) { finalLow = finalLow / sum * 100; finalMid = finalMid / sum * 100; finalHigh = finalHigh / sum * 100; }

        // 5. CONFIANÇA DINÂMICA (Módulo 5)
        double confScore   = _confidence.Score;
        
        // Decisão baseada na probabilidade de sucesso (>= 2x)
        double successProb = finalMid + finalHigh;
        
        bool shouldEnter;
        switch (_confidence.Mode)
        {
            case ConfidenceMode.AGGRESSIVE:
                shouldEnter = successProb >= 45; // Mais agressiva se confiança está alta
                break;
            case ConfidenceMode.CONSERVATIVE:
                shouldEnter = successProb >= 65; // Mais conservadora se confiança está baixa
                break;
            default:
                shouldEnter = successProb >= 55;
                break;
        }

        // Bloqueio extra se houve mudança de regime muito recente
        if (_regime.ShiftAge > 8) shouldEnter = false;

        var decision = new CasinoDecision
        {
            ChanceLow    = Math.Round(finalLow,  1),
            ChanceMid    = Math.Round(finalMid,  1),
            ChanceHigh   = Math.Round(finalHigh, 1),
            Confidence   = Math.Round(confScore,  1),
            ShouldEnter  = shouldEnter,
            Regime       = regime.Type.ToString(),
            PatternLabel = patLabel
        };

        _lastDecision = decision;

        sb.AppendLine("╔══════════════════════════════════════╗");
        sb.AppendLine("║       CASINO ADAPTIVE AI v2          ║");
        sb.AppendLine("╚══════════════════════════════════════╝");
        sb.AppendLine($"  <2x:  {finalLow:F1}% | 2-5x: {finalMid:F1}% | >5x: {finalHigh:F1}%");
        sb.AppendLine("");
        sb.AppendLine($"  PADRÃO: {patLabel}");
        sb.AppendLine($"  REGIME: {regime.Type} (Avg:{regime.AvgCrash:F2} Vol:{regime.Volatility:F2})");
        if (_regime.ShiftAge > 0)
            sb.AppendLine($"  ⚠️ MUDANÇA DE REGIME (Idade:{_regime.ShiftAge})");
        sb.AppendLine("");
        sb.AppendLine($"  {_confidence.GetSummary()}");
        sb.AppendLine($"  PESOS: Hist={wH:F2} Pat={wP:F2} Reg={wR:F2}");
        sb.AppendLine("");
        sb.AppendLine($"  DECISÃO: {(shouldEnter ? "✅ ENTRAR" : "❌ NÃO ENTRAR")}");

        decision.FullLog = sb.ToString();
        return decision;
    }

    private bool EvaluatePrediction(double actualCrash, CasinoDecision decision)
    {
        // Consideramos um acerto se a decisão de entrar resultou em sucesso (>=2x)
        // OU se a decisão de não entrar evitou um crash baixo (<2x)
        if (decision.ShouldEnter)
            return actualCrash >= 2.0;
        else
            return actualCrash < 2.0;
    }

    private void AdjustWeights(bool wasCorrect)
    {
        double step = 0.02;
        if (wasCorrect)
        {
            // Aumenta o peso do componente que mais contribuiu para a decisão correta
            // Simplificando: aumenta os pesos atuais levemente
            _wHist    = Math.Min(0.60, _wHist    + step * 0.33);
            _wPattern = Math.Min(0.60, _wPattern + step * 0.34);
            _wRegime  = Math.Min(0.60, _wRegime  + step * 0.33);
        }
        else
        {
            // Reduz pesos
            _wHist    = Math.Max(0.15, _wHist    - step * 0.33);
            _wPattern = Math.Max(0.15, _wPattern - step * 0.34);
            _wRegime  = Math.Max(0.15, _wRegime  - step * 0.33);
        }

        // Re-normalizar pesos para somarem 1
        double total = _wHist + _wPattern + _wRegime;
        _wHist /= total;
        _wPattern /= total;
        _wRegime /= total;
    }
}
