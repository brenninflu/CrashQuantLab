using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.AI;

public enum ConfidenceMode { AGGRESSIVE, NEUTRAL, CONSERVATIVE }

public class DynamicConfidence
{
    private readonly List<(bool hit, DateTime time)> _history = new();
    private const int WindowSize = 20;

    public double Score      { get; private set; } = 50;
    public ConfidenceMode Mode { get; private set; } = ConfidenceMode.NEUTRAL;
    public int    Hits       => _history.Count(h => h.hit);
    public int    Misses     => _history.Count(h => !h.hit);
    public int    Total      => _history.Count;

    public void Record(bool hit)
    {
        _history.Add((hit, DateTime.Now));
        if (_history.Count > WindowSize)
            _history.RemoveAt(0);
        Recalc();
    }

    private void Recalc()
    {
        if (_history.Count == 0) { Score = 50; Mode = ConfidenceMode.NEUTRAL; return; }

        // Módulo 5: ConfidenceScore = % de acerto recente (últimos 20)
        Score = _history.Count(h => h.hit) / (double)_history.Count * 100;

        if (Score > 70)      Mode = ConfidenceMode.AGGRESSIVE;
        else if (Score >= 40) Mode = ConfidenceMode.NEUTRAL;
        else                  Mode = ConfidenceMode.CONSERVATIVE;
    }

    public double GetWeight()
    {
        return Mode switch
        {
            ConfidenceMode.AGGRESSIVE   => 1.15,
            ConfidenceMode.CONSERVATIVE => 0.70,
            _                           => 1.00
        };
    }

    public string GetSummary()
    {
        return $"Confianca: {Score:F1}% [{Mode}] ({Hits}/{Total})";
    }
}
