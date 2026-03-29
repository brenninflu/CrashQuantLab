using System.Collections.Generic;

namespace CrashQuantLab.AI;

public class MultiplierAnalyzer
{
    private List<double> history = new();
    private List<double> speeds = new();

    private double last = 1;

    public string Analyze(double current)
    {
        double speed = current - last;

        speeds.Add(speed);

        last = current;

        if (speeds.Count < 20)
            return "";

        double avg = 0;

        foreach(var s in speeds)
            avg += s;

        avg /= speeds.Count;

        speeds.Clear();

        if (avg > 0.03)
            return "Multiplicador acelerando.";

        if (avg < 0.01)
            return "Multiplicador lento. Possível crash baixo.";

        return "Velocidade normal.";
    }

    public void AddCrash(double value)
    {
        history.Add(value);
    }
}