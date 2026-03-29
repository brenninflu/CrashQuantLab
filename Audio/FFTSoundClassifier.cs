using System;
using System.Linq;
using System.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace CrashQuantLab.Audio;

public class FFTSoundClassifier
{
    private double _lastCrashTime = 0;

    public string Classify(float[] samples)
    {
        if (samples.Length < 512)
            return "NONE";

        int size = 1024;

        Complex[] buffer = new Complex[size];

        for (int i = 0; i < size && i < samples.Length; i++)
            buffer[i] = new Complex(samples[i], 0);

        Fourier.Forward(buffer, FourierOptions.Matlab);

        double low = 0;
        double mid = 0;
        double high = 0;

        int sampleRate = 44100;

        for (int i = 0; i < buffer.Length / 2; i++)
        {
            double freq = i * sampleRate / size;
            double mag = buffer[i].Magnitude;

            if (freq < 300)
                low += mag;

            else if (freq < 2000)
                mid += mag;

            else if (freq < 8000)
                high += mag;
        }

        double total = low + mid + high;

        if (total < 1)
            return "NONE";

        double lowRatio = low / total;
        double midRatio = mid / total;
        double highRatio = high / total;

        double now = DateTime.Now.TimeOfDay.TotalSeconds;

        if (highRatio > 0.45 && now - _lastCrashTime > 2)
        {
            _lastCrashTime = now;
            return "CRASH_SOUND";
        }

        if (midRatio > 0.40)
            return "ROUND_START";

        if (lowRatio > 0.50)
            return "CAR_RUNNING";

        return "BETTING_PHASE";
    }
}