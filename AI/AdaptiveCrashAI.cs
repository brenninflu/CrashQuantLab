namespace CrashQuantLab.AI;

using System;
using System.Linq;
using System.Collections.Generic;

public class AdaptiveCrashAI
{
    private AIMemory memory;
    private PatternLearner learner;

    // 🔥 MEMÓRIA DE CURTO PRAZO (rodada atual)
    private Queue<double> _recentMultipliers = new();
    private Queue<double> _recentVelocity = new();

    private double _lastMult;
    private double _lastVel;

    public AdaptiveCrashAI()
    {
        memory = AIMemory.Load();
        learner = new PatternLearner();
    }
    
    // =============================
    // 📊 HISTÓRICO DE CRASH (LONGO PRAZO)
    // =============================
    public void AddCrash(double value)
    {
        memory.CrashHistory.Add(value);

        if (memory.CrashHistory.Count > 300)
            memory.CrashHistory.RemoveAt(0);

        memory.Save();
    }

    // =============================
    // ⚡ ATUALIZA CONTEXTO EM TEMPO REAL
    // =============================
    public void UpdateContext(double mult, double vel)
{
    // 🔹 memória instantânea (usada na IA)
    _lastMult = mult;
    _lastVel = vel;

    // 🔹 histórico curto (análise)
    _recentMultipliers.Enqueue(mult);
    _recentVelocity.Enqueue(vel);

    if (_recentMultipliers.Count > 20)
        _recentMultipliers.Dequeue();

    if (_recentVelocity.Count > 20)
        _recentVelocity.Dequeue();
}

    // =============================
    // 🧠 RESPOSTA INTELIGENTE
    // =============================
    public string Respond(string input)
    {
        input = input.ToLower();

        // =============================
        // 📚 APRENDIZADO MANUAL
        // =============================
        if (input.Contains("aprenda"))
        {
            string knowledge = input.Replace("aprenda", "").Trim();

            memory.Observations.Add(knowledge);
            memory.Save();

            return "🧠 Aprendi isso. Vou usar nas próximas análises.";
        }

        if (input.Contains("o que você aprendeu"))
        {
            if (memory.Observations.Count == 0)
                return "Ainda não aprendi nada novo.";

            return "📚 Aprendi recentemente: " +
                   string.Join(" | ", memory.Observations.TakeLast(5));
        }

        // =============================
        // 🔥 ANÁLISE COMPLETA
        // =============================
        if (input.Contains("analise") || input.Contains("crash"))
        {
            return FullAnalysis();
        }

        // =============================
        // 💬 DEFAULT INTELIGENTE
        // =============================
        return FullAnalysis();
    }

    // =============================
    // 🧠 CÉREBRO PRINCIPAL
    // =============================
    private string FullAnalysis()
    {
        if (memory.CrashHistory.Count < 10)
            return "Coletando dados... preciso de mais histórico.";

        double last = _lastMult;
        double vel = _lastVel;
        double avgVel = _recentVelocity.Count > 0 ? _recentVelocity.Average() : 0;

        double accel = CalculateAcceleration();

        double lowCrashRate = (double)memory.CrashHistory.Count(x => x < 2) / memory.CrashHistory.Count;
        double highCrashRate = (double)memory.CrashHistory.Count(x => x > 3) / memory.CrashHistory.Count;

        string trend = GetTrend(avgVel, accel);
        string pattern = GetPattern(lowCrashRate, highCrashRate);

        string risk = CalculateRisk(last, vel, accel, lowCrashRate);

        string prediction = BuildPrediction(last, trend, pattern, risk);

        return $"🧠 {prediction} | Tendência: {trend} | Padrão: {pattern} | Risco: {risk}";
    }

    // =============================
    // 📈 ACELERAÇÃO
    // =============================
    private double CalculateAcceleration()
    {
        if (_recentVelocity.Count < 3) return 0;

        var v = _recentVelocity.ToArray();

        return v[^1] - v[^2];
    }

    // =============================
    // 📊 TENDÊNCIA
    // =============================
    private string GetTrend(double avgVel, double accel)
    {
        if (avgVel > 0.03 && accel > 0)
            return "EXPLOSIVA";

        if (avgVel > 0.015)
            return "FORTE";

        if (avgVel > 0.008)
            return "NORMAL";

        return "LENTA";
    }

    // =============================
    // 📊 PADRÃO HISTÓRICO
    // =============================
    private string GetPattern(double low, double high)
    {
        if (low > 0.6)
            return "CRASH PRECOCE";

        if (high > 0.4)
            return "PAGANDO ALTO";

        return "EQUILIBRADO";
    }

    // =============================
    // ⚠️ RISCO
    // =============================
    private string CalculateRisk(double mult, double vel, double accel, double lowCrashRate)
    {
        if (mult < 2 && vel > 0.03 && accel > 0)
            return "ALTÍSSIMO";

        if (lowCrashRate > 0.6 && mult < 2)
            return "ALTO";

        if (mult > 3 && vel < 0.01)
            return "BAIXO";

        return "MODERADO";
    }

    // =============================
    // 🔮 PREVISÃO
    // =============================
    private string BuildPrediction(double mult, string trend, string pattern, string risk)
    {
        if (risk == "ALTÍSSIMO")
            return "Provável crash antes de 2x";

        if (pattern == "CRASH PRECOCE")
            return "Alta chance de crash baixo";

        if (trend == "EXPLOSIVA")
            return "Subida agressiva — cuidado com reversão";

        if (pattern == "PAGANDO ALTO")
            return "Pode buscar acima de 3x";

        return $"Mercado indefinido em {mult:F2}x";
    }

    public double PredictNextMultiplier(List<double> series)
    {
        if (series == null || series.Count < 3) return _lastMult;
        int take = Math.Min(10, series.Count);
        var tail = series.Skip(series.Count - take).ToList();
        double deltaSum = 0;
        for (int i = 1; i < tail.Count; i++)
            deltaSum += tail[i] - tail[i - 1];
        double avgDelta = deltaSum / Math.Max(1, tail.Count - 1);
        double next = _lastMult + avgDelta;
        next = Math.Max(1.0, Math.Min(100.0, next));
        return next;
    }

    public double GetMultiplierConfidence(double raw)
    {
        var mults = _recentMultipliers.ToArray();
        if (mults.Length < 4) return 0.5;
        int increases = 0;
        for (int i = 1; i < mults.Length; i++)
            if (mults[i] >= mults[i - 1]) increases++;
        double monotonicity = increases / (double)(mults.Length - 1);
        var vels = _recentVelocity.ToArray();
        double meanVel = vels.Average();
        double stdVel = Math.Sqrt(vels.Select(v => Math.Pow(v - meanVel, 2)).Average());
        double stability = 1.0 / (1.0 + stdVel * 50.0);
        double conf = (monotonicity * 0.6) + (stability * 0.4);
        conf = Math.Max(0.0, Math.Min(1.0, conf));
        return conf;
    }
}
