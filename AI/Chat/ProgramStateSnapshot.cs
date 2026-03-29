using System;
using System.Collections.Generic;

namespace CrashQuantLab.AI.Chat;

public sealed class ProgramStateSnapshot
{
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;

    public string SettingsSummary { get; init; } = "";

    public double CurrentMultiplier { get; init; }
    public bool RoundInProgress { get; init; }
    public double LastCrashDetected { get; init; }

    public IReadOnlyList<double> CrashHistoryTail { get; init; } = Array.Empty<double>();
    public IReadOnlyList<double> MultiplierHistoryTail { get; init; } = Array.Empty<double>();

    public string HistoryOcrText { get; init; } = "";
    public string AiLogTail { get; init; } = "";

    public string? GameFramePngBase64 { get; init; }
    public int GameFrameWidth { get; init; }
    public int GameFrameHeight { get; init; }

    public IReadOnlyList<AudioEventView> AudioTail { get; init; } = Array.Empty<AudioEventView>();

    public CrashTimingView? CrashTiming { get; init; }
}

public sealed class AudioEventView
{
    public string Type { get; init; } = "";
    public double FrequencyHz { get; init; }
    public double Amplitude { get; init; }
    public DateTime TimestampUtc { get; init; }
}

public sealed class CrashTimingView
{
    public int WindowSize { get; init; }
    public double AvgSeconds { get; init; }
    public double StdSeconds { get; init; }
    public double CurrentSeconds { get; init; }
    public double Deviation { get; init; }
    public double Confidence { get; init; }
    public string Mode { get; init; } = "";
    public int Streak { get; init; }
    public string Action { get; init; } = "";
}
