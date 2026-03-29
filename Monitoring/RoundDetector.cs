using System;

namespace CrashQuantLab.Monitoring;

public class RoundDetector
{
    private string _lastValue = "";
    private bool _roundActive = false;

    public event Action? OnRoundStart;
    public event Action<double>? OnRoundEnd;

    public void ProcessMultiplierText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        if (!_roundActive && text != "1.00x")
        {
            _roundActive = true;
            OnRoundStart?.Invoke();
        }

        if (_roundActive && text == "1.00x")
        {
            _roundActive = false;

            if (double.TryParse(
                _lastValue.Replace("x", "").Replace(",", "."),
                System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture,
                out double result))
            {
                OnRoundEnd?.Invoke(result);
            }
        }

        _lastValue = text;
    }
}