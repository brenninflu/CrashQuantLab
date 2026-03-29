namespace CrashQuantLab.AI;

public class CrashMarkovChain
{
    private readonly Dictionary<string, Dictionary<string, int>> _transitions = new();

    private string Classify(double crash)
    {
        if (crash < 1.5) return "LOW";
        if (crash < 3) return "MID";
        return "HIGH";
    }

    public void Learn(List<double> crashes)
    {
        if (crashes.Count < 2)
            return;

        for (int i = 1; i < crashes.Count; i++)
        {
            string prev = Classify(crashes[i - 1]);
            string current = Classify(crashes[i]);

            if (!_transitions.ContainsKey(prev))
                _transitions[prev] = new();

            if (!_transitions[prev].ContainsKey(current))
                _transitions[prev][current] = 0;

            _transitions[prev][current]++;
        }
    }

    public string Predict(double lastCrash)
    {
        string state = Classify(lastCrash);

        if (!_transitions.ContainsKey(state))
            return "Sem dados suficientes.";

        var transitions = _transitions[state];

        string next = transitions
            .OrderByDescending(x => x.Value)
            .First().Key;

        return $"Após {state}, tendência: {next}.";
    }
}