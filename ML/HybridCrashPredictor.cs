using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.ML;

public class HybridCrashPredictor
{
    private Queue<double> _recentMultipliers = new();
    private Queue<double> _recentSpeeds = new();

    private const int WINDOW = 10;

    public void AddMultiplier(double value)
    {
        if (_recentMultipliers.Count > 0)
        {
            double last = _recentMultipliers.Last();
            double speed = value - last;

            _recentSpeeds.Enqueue(speed);

            if (_recentSpeeds.Count > WINDOW)
                _recentSpeeds.Dequeue();
        }

        _recentMultipliers.Enqueue(value);

        if (_recentMultipliers.Count > WINDOW)
            _recentMultipliers.Dequeue();
    }

    public double PredictCrashRisk(string sound)
    {
        if (_recentMultipliers.Count < 5)
            return 0;

        double avgSpeed = _recentSpeeds.Count > 0
            ? _recentSpeeds.Average()
            : 0;

        double volatility = StdDev(_recentMultipliers);

        double multiplier = _recentMultipliers.Last();

        double risk = 0;

        if (multiplier > 5)
            risk += 0.2;

        if (multiplier > 10)
            risk += 0.3;

        if (avgSpeed < 0.02)
            risk += 0.2;

        if (volatility > 1.5)
            risk += 0.2;

        if (sound == "CRASH_SOUND")
            risk += 0.3;

        if (sound == "CAR_RUNNING")
            risk -= 0.05;

        return Math.Clamp(risk, 0, 1);
    }

    private double StdDev(IEnumerable<double> values)
    {
        double avg = values.Average();
        double sum = values.Sum(v => Math.Pow(v - avg, 2));

        return Math.Sqrt(sum / values.Count());
    }
}