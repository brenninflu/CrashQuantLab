namespace CrashQuantLab;

public sealed class SettingsTuningSnapshot
{
    public double MultOcr { get; init; }
    public double MultProcessed { get; init; }
    public int WhiteInk { get; init; }
    public bool WhiteDigitsLikely { get; init; }

    public double CrashOcr { get; init; }
    public int CrashInk { get; init; }
    public bool OrangeDigitsLikely { get; init; }
    public int CrashStableCount { get; init; }
    public double CrashStableValue { get; init; }

    public bool RoundInProgress { get; init; }
    public bool VisualResetDetected { get; init; }
}

