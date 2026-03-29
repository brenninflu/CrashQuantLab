using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab;

public class CrashEngine
{
    private readonly List<double> _history = new();

    public void AddResult(double multiplier)
    {
        _history.Add(multiplier);

        if (_history.Count > 200)
            _history.RemoveAt(0);
    }

    public double EstimateLambda()
    {
        if (_history.Count == 0)
            return 1.0;

        double mean = _history.Average();

        if (mean <= 0)
            return 1.0;

        return 1.0 / mean;
    }

    public double ProbabilityAbove(double target)
    {
        double lambda = EstimateLambda();
        return Math.Exp(-lambda * target);
    }

    public Dictionary<string, double> CalculateScenarios()
    {
    return new Dictionary<string, double>
    {
        { "1.20x", ProbabilityAbove(1.20) },
        { "1.40x", ProbabilityAbove(1.40) },
        { "1.60x", ProbabilityAbove(1.60) },
        { "2.00x", ProbabilityAbove(2.00) },
        { "5.00x", ProbabilityAbove(5.00) },
        { "10.00x", ProbabilityAbove(10.00) },
        { "20.00x", ProbabilityAbove(20.00) }
    };
  }
}