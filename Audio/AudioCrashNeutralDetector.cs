using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace CrashQuantLab.Audio;

public class AudioCrashNeuralDetector
{
    private const int FFT_SIZE = 1024;
    private const int SAMPLE_RATE = 44100;

    private Dictionary<string, double[]> _signatures = new();

    public void Train(string label, float[] samples)
    {
        var vector = ExtractFeature(samples);

        if (!_signatures.ContainsKey(label))
        {
            _signatures[label] = vector;
            return;
        }

        var old = _signatures[label];

        double[] merged = new double[vector.Length];

        for (int i = 0; i < vector.Length; i++)
            merged[i] = (old[i] + vector[i]) / 2;

        _signatures[label] = merged;
    }

    public string Predict(float[] samples)
    {
        if (_signatures.Count == 0)
            return "NONE";

        var vector = ExtractFeature(samples);

        string bestLabel = "NONE";
        double bestScore = double.MinValue;

        foreach (var kv in _signatures)
        {
            double score = CosineSimilarity(vector, kv.Value);

            if (score > bestScore)
            {
                bestScore = score;
                bestLabel = kv.Key;
            }
        }

        if (bestScore < 0.75)
            return "UNKNOWN";

        return bestLabel;
    }

    private double[] ExtractFeature(float[] samples)
    {
        Complex[] buffer = new Complex[FFT_SIZE];

        for (int i = 0; i < FFT_SIZE && i < samples.Length; i++)
            buffer[i] = new Complex(samples[i], 0);

        Fourier.Forward(buffer, FourierOptions.Matlab);

        int bands = 16;

        double[] feature = new double[bands];

        int bandSize = (FFT_SIZE / 2) / bands;

        for (int b = 0; b < bands; b++)
        {
            double sum = 0;

            for (int i = b * bandSize; i < (b + 1) * bandSize; i++)
                sum += buffer[i].Magnitude;

            feature[b] = sum;
        }

        double total = feature.Sum();

        if (total > 0)
        {
            for (int i = 0; i < feature.Length; i++)
                feature[i] /= total;
        }

        return feature;
    }

    private double CosineSimilarity(double[] a, double[] b)
    {
        double dot = 0;
        double magA = 0;
        double magB = 0;

        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }

        magA = Math.Sqrt(magA);
        magB = Math.Sqrt(magB);

        if (magA == 0 || magB == 0)
            return 0;

        return dot / (magA * magB);
    }
}