using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.Statistics;

public class CrashAIEngine
{
    private List<double> _crashes = new();

    public void AddCrash(double value)
    {
        _crashes.Add(value);

        if (_crashes.Count > 5000)
            _crashes.RemoveAt(0);
    }

    public int TotalRounds()
    {
        return _crashes.Count;
    }

    public double ProbabilityAbove(double target)
    {
        if (_crashes.Count == 0)
            return 0;

        int count = _crashes.Count(x => x >= target);

        return (double)count / _crashes.Count * 100;
    }

    public double ProbabilityBelow(double target)
    {
        if (_crashes.Count == 0)
            return 0;

        int count = _crashes.Count(x => x < target);

        return (double)count / _crashes.Count * 100;
    }

    // risco real baseado nas ultimas rodadas
    public double RecentRiskLowCrash()
    {
        if (_crashes.Count < 20)
            return 50;

        var last = _crashes.TakeLast(20);

        int low = last.Count(x => x < 1.10);

        return (double)low / 20 * 100;
    }

    public string Decision()
    {
        if (_crashes.Count < 30)
            return "COLETANDO DADOS";

        double risk = RecentRiskLowCrash();
        double probSafe = ProbabilityAbove(1.10);

        if (risk > 40)
            return "NÃO ENTRAR";

        if (probSafe < 35)
            return "NÃO ENTRAR";

        return "ENTRAR";
    }
}