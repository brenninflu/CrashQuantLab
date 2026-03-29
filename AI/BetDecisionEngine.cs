namespace CrashQuantLab.AI;

public class BetDecisionEngine
{
    public string Decide(double predictedCrash)
    {
        if (predictedCrash >= 2.0)
        {
            return $"ENTRA\nPrevisão média: {predictedCrash:F2}x";
        }

        return $"EVITAR\nPrevisão média: {predictedCrash:F2}x";
    }
}