using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CrashQuantLab.AI;

public class SelfLearningAI
{
    private List<double> _crashes = new();
    private List<double> _tempos = new();
    private List<string> _audioEvents = new();
    
    private Dictionary<string, List<double>> _patterns = new();
    
    private double _lastPredictedValue = 0;
    private int _correctPredictions = 0;
    private int _totalPredictions = 0;
    private double _accuracy = 0;
    private List<bool> _recentSuccess = new();

    private readonly PatternIntelligence _patternAI = new();
    public PatternIntelligence PatternAI => _patternAI;

    public double Accuracy => _accuracy;

    public void BootstrapHistory(List<double> crashes)
    {
        _patternAI.BootstrapHistory(crashes);
    }

    public double GetProbAbove(double threshold)
    {
        if (_crashes.Count < 10) return 0;
        
        double historicProb = (_crashes.Count(v => v >= threshold) / (double)_crashes.Count) * 100;
        
        double patternProb = historicProb;
        string currentPattern = GetPatternKey(_crashes.TakeLast(3).ToList());

        if (_patterns.ContainsKey(currentPattern))
        {
            var outcomes = _patterns[currentPattern];
            patternProb = (outcomes.Count(v => v >= threshold) / (double)outcomes.Count) * 100;
        }

        double legacyBlend = (patternProb * 0.7) + (historicProb * 0.3);

        var piDecision = _patternAI.Evaluate(_crashes, historicProb, _accuracy);
        double piProb = threshold < 2.0
            ? 100 - piDecision.ChanceLow
            : threshold < 5.0
                ? piDecision.ChanceMid + piDecision.ChanceHigh
                : piDecision.ChanceHigh;

        double regimeWeight = _patternAI.Regime.GetPatternWeight();
        return (legacyBlend * (1 - regimeWeight * 0.35)) + (piProb * (regimeWeight * 0.35));
    }

    private List<double> _lastHistorySequence = new();
    private int _historyStabilityCount = 0;

    public List<double> ValidateHistorySequence(List<double> currentSequence)
    {
        if (currentSequence.Count < 4) return new List<double>();

        bool isSame = currentSequence.SequenceEqual(_lastHistorySequence);

        if (isSame)
            _historyStabilityCount++;
        else
        {
            _lastHistorySequence = currentSequence;
            _historyStabilityCount = 1;
        }

        if (_historyStabilityCount >= 4)
            return currentSequence;

        return new List<double>();
    }

    public void AddCrash(double value, double tempo)
    {
        if (_lastPredictedValue > 0)
            ValidateLastPrediction(value);

        if (_crashes.Count >= 3)
        {
            string patternKey = GetPatternKey(_crashes.TakeLast(3).ToList());
            if (!_patterns.ContainsKey(patternKey)) _patterns[patternKey] = new();
            _patterns[patternKey].Add(value);
        }

        _crashes.Add(value);
        _tempos.Add(tempo);

        if (_crashes.Count > 500)
        {
            _crashes.RemoveAt(0);
            _tempos.RemoveAt(0);
        }

        _patternAI.AddCrash(_crashes);
    }

    private void ValidateLastPrediction(double actualValue)
    {
        _totalPredictions++;

        bool success = (_lastPredictedValue >= 2.0 && actualValue >= 2.0) ||
                       (_lastPredictedValue < 2.0 && actualValue < 2.0);

        if (success) _correctPredictions++;

        _recentSuccess.Add(success);
        if (_recentSuccess.Count > 20) _recentSuccess.RemoveAt(0);

        _accuracy = (_correctPredictions / (double)_totalPredictions) * 100;
        _lastPredictedValue = 0;
    }

    private string GetPatternKey(List<double> sequence)
    {
        return string.Join("-", sequence.Select(v =>
            v < 2.0 ? "L" : (v < 5.0 ? "M" : "H")));
    }

    public void AddAudioEvent(string eventName)
    {
        _audioEvents.Add(eventName);
        if (_audioEvents.Count > 50) _audioEvents.RemoveAt(0);
    }

    public double GetExpectedMultiplier(List<double> chart)
    {
        if (chart == null || chart.Count < 3) return 1.0;
        int take = Math.Min(12, chart.Count);
        var tail = chart.Skip(chart.Count - take).ToList();
        double deltaSum = 0;
        for (int i = 1; i < tail.Count; i++)
            deltaSum += tail[i] - tail[i - 1];
        double avgDelta = deltaSum / Math.Max(1, tail.Count - 1);
        double next = tail[^1] + avgDelta;
        if (double.IsNaN(next) || double.IsInfinity(next)) return tail[^1];
        next = Math.Max(1.0, Math.Min(100.0, next));
        return next;
    }

    public void AddAudioPattern(CrashQuantLab.Audio.AudioEventData data)
    {
        _audioEvents.Add(data.Type.ToString());
        if (_audioEvents.Count > 50) _audioEvents.RemoveAt(0);
    }

    public void LearnFromAudioStats(int crashCount, double avgFreq, int patternShiftRate)
    {
        _ = crashCount;
        _ = avgFreq;
        _ = patternShiftRate;
    }

    public bool ShouldTrust()
    {
        if (_totalPredictions < 10) return true;

        double momentum = GetMomentum();
        return _accuracy > 55 && momentum > -10;
    }

    public string Respond(string message)
    {
        if (_crashes.Count < 5)
            return "🧠 IA: Sincronizando histórico do jogo...";

        double mediaRecente = _crashes.TakeLast(10).Average();

        string currentPattern = GetPatternKey(_crashes.TakeLast(3).ToList());
        double patternPrediction = 0;
        string patternInsight = "Padrão inédito";

        if (_patterns.ContainsKey(currentPattern))
        {
            var outcomes = _patterns[currentPattern];
            patternPrediction = outcomes.Average();

            double probHighAfter = (outcomes.Count(v => v >= 2.0) / (double)outcomes.Count) * 100;
            patternInsight = $"Histórico: {probHighAfter:F0}% > 2x após {currentPattern}";
        }

        string mood = GetMarketMood();
        double momentum = GetMomentum();
        string cycle = GetCyclePhase();

        // 🔥 PROBABILIDADES PRIMEIRO
        double prob150 = GetProbAbove(1.50);
        double prob200 = GetProbAbove(2.00);
        double prob300 = GetProbAbove(3.0);

        // =============================
        // 🔥 ALVO INTELIGENTE V2
        // =============================
        double baseValue = patternPrediction > 0 ? patternPrediction : mediaRecente;

        double ajuste = 0;

        // Momentum
        if (momentum > 20) ajuste += baseValue * 0.25;
        else if (momentum > 10) ajuste += baseValue * 0.15;
        else if (momentum < -20) ajuste -= baseValue * 0.25;
        else if (momentum < -10) ajuste -= baseValue * 0.15;

        // Probabilidades
        if (prob200 > 60) ajuste += 0.5;
        else if (prob200 < 40) ajuste -= 0.4;

        if (prob300 > 40) ajuste += 0.7;
        else if (prob300 < 20) ajuste -= 0.5;

        // Padrão
        if (patternPrediction > 0)
        {
            if (patternPrediction > baseValue)
                ajuste += 0.3;
            else
                ajuste -= 0.2;
        }

        // Ciclo
        if (cycle.Contains("EUFORIA")) ajuste += 1.0;
        if (cycle.Contains("ESGOTAMENTO")) ajuste -= 0.8;

        _lastPredictedValue = baseValue + ajuste;

        // LIMITADOR
        if (_lastPredictedValue < 1.1) _lastPredictedValue = 1.1;
        if (_lastPredictedValue > 10) _lastPredictedValue = 10;

        // =============================

        StringBuilder sb = new StringBuilder();

        sb.AppendLine("╔════════════════════════════════════╗");
        sb.AppendLine("║        🧠 MOMENTO DO JOGO          ║");
        sb.AppendLine("╚════════════════════════════════════╝");
        sb.AppendLine("");
        sb.AppendLine($"   🎯 ALVO ESTIMADO:   >> {_lastPredictedValue:F2}x <<");
        sb.AppendLine("");
        sb.AppendLine($"   📊 CHANCE > 1.50x: {prob150:F1}%");
        sb.AppendLine($"   📊 CHANCE > 2.00x: {prob200:F1}%");
        sb.AppendLine($"   📊 CHANCE > 3.00x: {prob300:F1}%");
        sb.AppendLine("");
        sb.AppendLine($"   📈 Precisão IA: {_accuracy:F1}%");
        sb.AppendLine($"   🌊 Momentum: {(momentum > 0 ? "+" : "")}{momentum:F1}");
        sb.AppendLine($"   🔁 Ciclo Atual: {cycle}");
        sb.AppendLine($"   📊 Contexto: {mood}");
        sb.AppendLine($"   🧩 Memória: {patternInsight}");

        if (_accuracy > 70 && momentum > 20)
            sb.AppendLine("\n   🔥 MOMENTO EXCELENTE: Alta previsibilidade!");
        else if (momentum < -30)
            sb.AppendLine("\n   ❄️ MOMENTO FRIO: Evite entradas agressivas.");

        return sb.ToString();
    }

    private double GetMomentum()
    {
        if (_crashes.Count < 10) return 0;

        var last5 = _crashes.TakeLast(5).Average();
        var prev5 = _crashes.TakeLast(10).Take(5).Average();

        return ((last5 - prev5) / prev5) * 100;
    }

    private string GetCyclePhase()
    {
        var last20 = _crashes.TakeLast(Math.Min(20, _crashes.Count)).ToList();
        double avg = last20.Average();

        if (avg < 1.8) return "📉 ESGOTAMENTO (Banca sendo limpa)";
        if (avg > 3.5) return "🔥 EUFORIA (Momento de lucro)";
        if (last20.TakeLast(5).Average() > avg) return "📈 RECUPERAÇÃO";
        return "⚖️ ESTABILIDADE";
    }

    private string GetMarketMood()
    {
        var last10 = _crashes.TakeLast(Math.Min(10, _crashes.Count)).ToList();

        int lows = last10.Count(v => v < 1.5);
        int highs = last10.Count(v => v > 5.0);

        if (lows >= 6) return "⚠️ ALTO RISCO (Sequência baixa)";
        if (highs >= 3) return "🔥 OPORTUNIDADE (Sequência alta)";
        return "📊 PADRÃO NORMAL";
    }
}
