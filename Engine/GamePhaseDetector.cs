namespace CrashQuantLab.Engine;

public enum GamePhase
{
    Waiting,
    Running,
    Crashed
}

public class GamePhaseDetector
{
    private GamePhase _current = GamePhase.Waiting;

    private double _lastMultiplier = 1.0;

    public GamePhase Update(double multiplier, bool orange)
    {
        if (orange)
        {
            _current = GamePhase.Crashed;
            return _current;
        }

        if (multiplier > _lastMultiplier + 0.01)
        {
            _current = GamePhase.Running;
        }
        else
        {
            if (_current == GamePhase.Running)
                _current = GamePhase.Waiting;
        }

        _lastMultiplier = multiplier;

        return _current;
    }

    public GamePhase Current => _current;
}