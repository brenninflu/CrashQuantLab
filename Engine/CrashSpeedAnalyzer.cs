namespace CrashQuantLab.Engine;

public class CrashSpeedAnalyzer
{
    private double _lastMultiplier = 1;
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

    public string Analyze()
    {
        if (Velocity > 6)
            return "Subida rápida.";

        if (Velocity < 1)
            return "Subida lenta.";

        return "";
    }
}