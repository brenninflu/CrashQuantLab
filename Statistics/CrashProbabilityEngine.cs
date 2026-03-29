using System.Collections.Generic;
using System.Linq;

namespace CrashQuantLab.Statistics
{
    public class CrashProbabilityEngine
    {
        private List<double> _history = new();

        public void AddCrash(double multiplier)
        {
            _history.Add(multiplier);
        }

        public int TotalRounds()
        {
            return _history.Count;
        }

        public double ProbabilityAbove(double target)
        {
            if (_history.Count == 0)
                return 0;

            int count = _history.Count(x => x >= target);

            return (double)count / _history.Count * 100.0;
        }

        public double Average()
        {
            if (_history.Count == 0)
                return 0;

            return _history.Average();
        }
    }
}