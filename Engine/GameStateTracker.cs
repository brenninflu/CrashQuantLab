using System;

namespace CrashQuantLab.Engine;

public enum GameState
{
    Waiting,
    Running,
    Crash
}

public class GameStateTracker
{
    public GameState CurrentState = GameState.Waiting;

    private DateTime orangeStart;

    public bool Update(double multiplier, bool orangeDetected)
    {
        if (orangeDetected)
        {
            if (CurrentState != GameState.Crash)
            {
                orangeStart = DateTime.Now;
                CurrentState = GameState.Crash;
            }

            if ((DateTime.Now - orangeStart).TotalMilliseconds > 1000)
                return true;
        }

        if (multiplier > 1.01)
            CurrentState = GameState.Running;

        return false;
    }
}