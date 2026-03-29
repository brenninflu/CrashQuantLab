namespace CrashQuantLab;

public sealed class SettingsValues
{
    public int CrashInkMin { get; init; }
    public double CrashDelta { get; init; }
    public int CrashStableFrames { get; init; }
    public int CrashStableFramesStrong { get; init; }
    public double CrashCooldownSec { get; init; }
    public double CrashRisingDelta { get; init; }
    public int CrashInkMax { get; init; }

    public double MultMaxJumpFactor { get; init; }
    public double MultMaxJumpMin { get; init; }
    public double MultMaxJumpMax { get; init; }
    public double MultMaxAdvancePerSec { get; init; }
    public bool MultUseTracker { get; init; }
    public bool MultUseAiSmooth { get; init; }
}
