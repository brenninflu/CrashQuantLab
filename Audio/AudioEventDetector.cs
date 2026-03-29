using System;
using NAudio.Wave;

namespace CrashQuantLab.Audio;

public enum AudioEventType
{
    GameStart,
    BettingPhase,
    MultiplierRunning,
    PatternChange,
    Crash
}

public class AudioEventData
{
    public AudioEventType Type { get; set; }
    public double Frequency { get; set; }
    public double Amplitude { get; set; }
    public DateTime Timestamp { get; set; }
}

public class AudioEventDetector
{
    private WasapiLoopbackCapture _capture;

    private AudioCrashNeuralDetector _ai = new();

    public event Action<string>? OnGameSound;
    public event Action<AudioEventData>? OnGameAudioEvent;

    private string _lastSound = "";
    private DateTime _lastEvent = DateTime.MinValue;

    public AudioEventDetector()
    {
        _capture = new WasapiLoopbackCapture();
        _capture.DataAvailable += Capture_DataAvailable;
    }

    public void Start()
    {
        _capture.StartRecording();
    }

    private void Capture_DataAvailable(object? sender, WaveInEventArgs e)
    {
        int samples = e.BytesRecorded / 4;

        float[] buffer = new float[samples];

        for (int i = 0; i < samples; i++)
            buffer[i] = BitConverter.ToSingle(e.Buffer, i * 4);

        string sound = _ai.Predict(buffer);

        if (sound == _lastSound &&
            (DateTime.Now - _lastEvent).TotalSeconds < 1)
            return;

        _lastSound = sound;
        _lastEvent = DateTime.Now;

        if (sound != "NONE" && sound != "UNKNOWN")
            OnGameSound?.Invoke(sound);

        var data = new AudioEventData
        {
            Type = MapType(sound),
            Frequency = EstimateFrequency(buffer),
            Amplitude = ComputeRms(buffer),
            Timestamp = DateTime.Now
        };
        OnGameAudioEvent?.Invoke(data);
    }

    public void Train(string label, float[] samples)
    {
        _ai.Train(label, samples);
    }

    private static AudioEventType MapType(string label)
    {
        label = label.ToUpperInvariant();
        return label switch
        {
            "CRASH" => AudioEventType.Crash,
            "RUN" or "MULTIPLIER" => AudioEventType.MultiplierRunning,
            "BET" or "BETTING" => AudioEventType.BettingPhase,
            "START" => AudioEventType.GameStart,
            "PATTERN" or "SHIFT" => AudioEventType.PatternChange,
            _ => AudioEventType.PatternChange
        };
    }

    private static double ComputeRms(float[] samples)
    {
        if (samples.Length == 0) return 0;
        double sum = 0;
        for (int i = 0; i < samples.Length; i++)
            sum += samples[i] * samples[i];
        return Math.Sqrt(sum / samples.Length);
    }

    private static double EstimateFrequency(float[] samples)
    {
        if (samples.Length < 2) return 0;
        int zeroCrossings = 0;
        for (int i = 1; i < samples.Length; i++)
        {
            if ((samples[i - 1] >= 0 && samples[i] < 0) ||
                (samples[i - 1] < 0 && samples[i] >= 0))
                zeroCrossings++;
        }
        double durationSeconds = samples.Length / 44100.0;
        double crossingsPerSecond = zeroCrossings / Math.Max(0.0001, durationSeconds);
        return crossingsPerSecond / 2.0;
    }
}
