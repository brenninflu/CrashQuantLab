namespace CrashQuantLab.AI;

public class VolatilityAnalyzer
{
    public string Analyze(List<double> crashes)
    {
        if (crashes.Count < 20)
            return "Analisando volatilidade...";

        double avg = crashes.Average();

        double variance =
            crashes.Sum(x => Math.Pow(x - avg, 2)) / crashes.Count;

        double volatility = Math.Sqrt(variance);

        if (volatility < 1)
            return "Baixa volatilidade.";

        if (volatility > 4)
            return "Alta volatilidade.";

        return "Volatilidade média.";
    }
}