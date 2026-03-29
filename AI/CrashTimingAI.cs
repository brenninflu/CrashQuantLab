using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.AI;

public sealed class CrashTimingAI
{
    private readonly List<CrashTimeRecord> _records = new();

    public IReadOnlyList<CrashTimeRecord> Records => _records;

    public int WindowSize { get; set; } = 20;

    public void Bootstrap(IEnumerable<CrashTimeRecord> records)
    {
        _records.Clear();
        _records.AddRange(records.Where(r => r.TimestampUtc != DateTime.MinValue).OrderBy(r => r.TimestampUtc));
    }

    public void Add(double crashValue, DateTime timestampUtc, double secondsSinceLastCrash)
    {
        _records.Add(new CrashTimeRecord
        {
            CrashValue = crashValue,
            TimestampUtc = timestampUtc,
            SecondsSinceLastCrash = secondsSinceLastCrash
        });

        if (_records.Count > 2000)
            _records.RemoveRange(0, _records.Count - 2000);
    }

    public CrashTimingDecision Evaluate()
    {
        var intervals = _records
            .Where(r => r.SecondsSinceLastCrash > 0 && r.SecondsSinceLastCrash < 3600)
            .Select(r => r.SecondsSinceLastCrash)
            .ToList();

        if (intervals.Count < 6)
            return CrashTimingDecision.None("Poucos dados");

        int n = Math.Max(6, Math.Min(WindowSize, intervals.Count));
        var window = intervals.TakeLast(n).ToList();

        double mean = window.Average();
        double std = Math.Sqrt(window.Select(v => Math.Pow(v - mean, 2)).Average());

        double current = window[^1];
        double deviation = mean > 0.0001 ? current / mean : 1.0;

        var mode = deviation < 0.80 ? CrashTimingMode.Fast
                 : deviation > 1.20 ? CrashTimingMode.Slow
                 : CrashTimingMode.Normal;

        int streak = 0;
        for (int i = window.Count - 1; i >= 0; i--)
        {
            double d = window[i] / mean;
            var m = d < 0.80 ? CrashTimingMode.Fast
                  : d > 1.20 ? CrashTimingMode.Slow
                  : CrashTimingMode.Normal;

            if (m == mode) streak++;
            else break;
        }

        double cv = mean > 0.0001 ? std / mean : 1.0;
        double stability = 1.0 - Math.Min(1.0, cv);
        double consistency = Math.Min(1.0, streak / 6.0);

        double confidence = (stability * 0.60) + (consistency * 0.40);
        confidence = Math.Max(0.0, Math.Min(1.0, confidence));

        if (confidence < 0.50)
            return CrashTimingDecision.None("Padrão temporal inconsistente", mean, std, current, deviation, confidence, mode, streak, n);

        var strength = confidence > 0.80 ? TimingInterferenceStrength.Strong : TimingInterferenceStrength.Light;

        string action = mode switch
        {
            CrashTimingMode.Fast => "Reduzir risco (ritmo rápido)",
            CrashTimingMode.Slow => "Aumentar agressividade (ritmo lento)",
            _ => "Manter neutro (ritmo normal)"
        };

        return new CrashTimingDecision
        {
            ShouldInterfere = true,
            Strength = strength,
            Action = action,
            AvgSeconds = mean,
            StdSeconds = std,
            CurrentSeconds = current,
            Deviation = deviation,
            Confidence = confidence,
            Mode = mode,
            Streak = streak,
            SampleSize = n
        };
    }
}

public enum CrashTimingMode
{
    Normal,
    Fast,
    Slow
}

public enum TimingInterferenceStrength
{
    None,
    Light,
    Strong
}

public sealed class CrashTimingDecision
{
    public bool ShouldInterfere { get; set; }
    public TimingInterferenceStrength Strength { get; set; } = TimingInterferenceStrength.None;
    public string Action { get; set; } = "";

    public double AvgSeconds { get; set; }
    public double StdSeconds { get; set; }
    public double CurrentSeconds { get; set; }
    public double Deviation { get; set; } = 1.0;
    public double Confidence { get; set; }
    public CrashTimingMode Mode { get; set; } = CrashTimingMode.Normal;
    public int Streak { get; set; }
    public int SampleSize { get; set; }
    public string Reason { get; set; } = "";

    public static CrashTimingDecision None(string reason) =>
        new() { ShouldInterfere = false, Strength = TimingInterferenceStrength.None, Reason = reason };

    public static CrashTimingDecision None(string reason, double avg, double std, double current, double deviation, double conf, CrashTimingMode mode, int streak, int n) =>
        new()
        {
            ShouldInterfere = false,
            Strength = TimingInterferenceStrength.None,
            Reason = reason,
            AvgSeconds = avg,
            StdSeconds = std,
            CurrentSeconds = current,
            Deviation = deviation,
            Confidence = conf,
            Mode = mode,
            Streak = streak,
            SampleSize = n
        };
}

public sealed class CrashTimeRecord
{
    public double CrashValue { get; set; }
    public DateTime TimestampUtc { get; set; }
    public double SecondsSinceLastCrash { get; set; }
}

