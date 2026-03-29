namespace CrashQuantLab.AI;

public class PatternLearner
{
    public string Analyze(List<double> crashes)
    {
        if (crashes.Count < 10)
            return "Coletando padrões...";

        double avg = crashes.Average();

        int low = crashes.Count(x => x < 1.4);
        int high = crashes.Count(x => x >= 3);

        double lowRate = (double)low / crashes.Count;
        double highRate = (double)high / crashes.Count;

        if (lowRate > 0.65)
            return "Sequência de crashes baixos.";

        if (highRate > 0.35)
            return "Rodadas altas frequentes.";

        return $"Média recente: {avg:F2}x";
    }
}