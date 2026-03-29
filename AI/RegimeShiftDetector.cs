using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.AI;

public enum RegimeType { LOW, MID, HIGH, CHAOTIC }

public class PatternRegime
{
    public RegimeType Type       { get; set; }
    public double     AvgCrash   { get; set; }
    public double     Volatility { get; set; }
    public int        Duration   { get; set; }
    public DateTime   DetectedAt { get; set; } = DateTime.Now;

    public double PctLow  { get; set; }
    public double PctMid  { get; set; }
    public double PctHigh { get; set; }

    public override string ToString() => Type switch
    {
        RegimeType.LOW     => $"LOW  avg:{AvgCrash:F2} vol:{Volatility:F2}",
        RegimeType.MID     => $"MID  avg:{AvgCrash:F2} vol:{Volatility:F2}",
        RegimeType.HIGH    => $"HIGH avg:{AvgCrash:F2} vol:{Volatility:F2}",
        RegimeType.CHAOTIC => $"CAOS avg:{AvgCrash:F2} vol:{Volatility:F2}",
        _ => ""
    };
}

public class RegimeShiftDetector
{
    public PatternRegime  CurrentRegime  { get; private set; } = new() { Type = RegimeType.MID };
    public PatternRegime? PreviousRegime { get; private set; }
    public bool           ShiftDetected  { get; private set; }
    public int            ShiftAge       { get; private set; }

    public event Action<PatternRegime, PatternRegime>? OnShiftDetected;

    private int  _stableCount   = 0;
    private const int StableRequired = 5;

    public void Update(List<double> crashes)
    {
        ShiftDetected = false;
        if (ShiftAge > 0) ShiftAge--;

        if (crashes.Count < 10) return;

        // Módulo 3: Analisar 10, 20 e 30 crashes
        var r10 = Classify(crashes.TakeLast(10).ToList());
        var r20 = Classify(crashes.TakeLast(Math.Min(20, crashes.Count)).ToList());
        var r30 = Classify(crashes.TakeLast(Math.Min(30, crashes.Count)).ToList());

        // Priorizar dados recentes para detecção de mudança, mas usar média ponderada para o regime atual
        var regime = r10; // Mudar prioritariamente pelo curto prazo
        regime.AvgCrash = (r10.AvgCrash * 0.5) + (r20.AvgCrash * 0.3) + (r30.AvgCrash * 0.2);

        if (regime.Type != CurrentRegime.Type)
        {
            _stableCount++;
            if (_stableCount >= StableRequired)
            {
                PreviousRegime = CurrentRegime;
                CurrentRegime  = regime;
                ShiftDetected  = true;
                ShiftAge       = 12; // Aumentado levemente para esfriar a IA
                _stableCount   = 0;
                OnShiftDetected?.Invoke(PreviousRegime, CurrentRegime);
            }
        }
        else
        {
            CurrentRegime = regime;
            _stableCount  = 0;
        }
    }

    private PatternRegime Classify(List<double> window)
    {
        double avg      = window.Average();
        double stdDev   = StdDev(window, avg);
        double pctLow   = window.Count(v => v <  2.0) / (double)window.Count;
        double pctMid   = window.Count(v => v >= 2.0 && v < 5.0) / (double)window.Count;
        double pctHigh  = window.Count(v => v >= 5.0) / (double)window.Count;

        RegimeType type;

        if (stdDev > 3.5 && pctLow > 0.20 && pctHigh > 0.15)
            type = RegimeType.CHAOTIC;
        else if (avg < 2.0 && pctLow >= 0.55)
            type = RegimeType.LOW;
        else if (avg > 4.0 && pctHigh >= 0.25)
            type = RegimeType.HIGH;
        else
            type = RegimeType.MID;

        return new PatternRegime
        {
            Type       = type,
            AvgCrash   = avg,
            Volatility = stdDev,
            Duration   = window.Count,
            DetectedAt = DateTime.Now,
            PctLow     = pctLow  * 100,
            PctMid     = pctMid  * 100,
            PctHigh    = pctHigh * 100
        };
    }

    public double GetPatternWeight()
    {
        if (ShiftAge > 6) return 0.40;
        if (ShiftAge > 0) return 0.65;
        return 1.0;
    }

    public string GetRegimeSummary()
    {
        string shift = ShiftDetected || ShiftAge > 0
            ? $" ⚡ MUDOU de {PreviousRegime?.Type}"
            : "";

        return $"Regime: {CurrentRegime}{shift}\n" +
               $"  <2x:{CurrentRegime.PctLow:F0}%  2-5x:{CurrentRegime.PctMid:F0}%  >5x:{CurrentRegime.PctHigh:F0}%";
    }

    private static double StdDev(List<double> vals, double avg)
    {
        if (vals.Count < 2) return 0;
        return Math.Sqrt(vals.Average(v => Math.Pow(v - avg, 2)));
    }
}
