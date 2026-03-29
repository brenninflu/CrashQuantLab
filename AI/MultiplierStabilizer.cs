using System.Collections.Generic;

namespace CrashQuantLab.AI;

public class MultiplierStabilizer
{
    private Queue<double> _buffer = new();

    public double Filter(double value)
    {
        if (value < 1 || value > 100)
            return 1;

        _buffer.Enqueue(value);

        if (_buffer.Count > 4)
            _buffer.Dequeue();

        double max = 0;

        foreach (var v in _buffer)
            if (v > max)
                max = v;

        return max;
    }
}