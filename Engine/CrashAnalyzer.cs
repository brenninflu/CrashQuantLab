using System;
using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab;

public class CrashAnalyzer
{
    private List<double> history = new();

    public void AddRound(double multiplier)
    {
        history.Add(multiplier);

        SaveToFile(multiplier);
    }

    private void SaveToFile(double multiplier)
    {
        string path = "Data/history.csv";

        string line = $"{DateTime.Now},{multiplier}";

        System.IO.File.AppendAllText(path, line + "\n");
    }

    public int TotalRounds => history.Count;

    public double Average()
    {
        if (history.Count == 0)
            return 0;

        return history.Average();
    }

    public double ProbabilityAbove(double value)
    {
        if (history.Count == 0)
            return 0;

        int count = history.Count(x => x >= value);

        return (double)count / history.Count;
    }

    public bool ShouldEnter()
    {
        if (history.Count < 30)
            return false;

        double p2x = ProbabilityAbove(2);

        return p2x > 0.40;
    }
}