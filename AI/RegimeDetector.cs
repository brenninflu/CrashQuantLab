namespace CrashQuantLab.AI;

public class RegimeDetector
{
    public string Detect(List<double> crashes)
    {
        if (crashes.Count < 15)
            return "Coletando dados.";

        int low = crashes.Count(x => x < 1.3);

        if (low > crashes.Count * 0.7)
            return "Possível modo limpa banca.";

        int high = crashes.Count(x => x > 5);

        if (high > crashes.Count * 0.3)
            return "Modo pagador detectado.";

        return "Modo neutro.";
    }
}