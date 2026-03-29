namespace CrashQuantLab.Engine;

public class MultiplierVelocityDetector
{
    private double _lastMultiplier = 1.0;
    private DateTime _lastTime = DateTime.Now;

    public double Velocity { get; private set; }

    public double Update(double multiplier)
    {
        var now = DateTime.Now;

        double deltaValue = multiplier - _lastMultiplier;
        double deltaTime = (now - _lastTime).TotalSeconds;

        if (deltaTime > 0)
            Velocity = deltaValue / deltaTime;

        _lastMultiplier = multiplier;
        _lastTime = now;

        return Velocity;
    }

    public bool IsDanger()
    {
        return Velocity > 5;
    }
}