using System;
using System.Windows;
using System.Windows.Threading;

namespace CrashQuantLab;

public partial class SettingsWindow : Window
{
    private readonly MainWindow _main;
    private readonly DispatcherTimer _timer;
    private bool _syncing;
    private DispatcherTimer? _saveToastTimer;

    public SettingsWindow(MainWindow main)
    {
        _main = main;
        _syncing = true;
        InitializeComponent();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => RefreshLive();
        _timer.Start();

        Loaded += (_, _) => SyncFromMain();
        Closing += SettingsWindow_Closing;
        Closed += (_, _) => _timer.Stop();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _main.ApplySettingsBatch(new SettingsValues
            {
                CrashInkMin = (int)CrashInkMinSlider.Value,
                CrashInkMax = (int)CrashInkMaxSlider.Value,
                CrashDelta = CrashDeltaSlider.Value,
                CrashStableFrames = (int)CrashStableSlider.Value,
                CrashStableFramesStrong = (int)CrashStableStrongSlider.Value,
                CrashCooldownSec = CrashCooldownSlider.Value,
                CrashRisingDelta = CrashRisingDeltaSlider.Value,
                MultMaxJumpFactor = MultJumpFactorSlider.Value,
                MultMaxJumpMin = MultJumpMinSlider.Value,
                MultMaxJumpMax = MultJumpMaxSlider.Value,
                MultMaxAdvancePerSec = MultMaxPerSecSlider.Value,
                MultUseTracker = MultUseTrackerCheck.IsChecked == true,
                MultUseAiSmooth = MultUseAiSmoothCheck.IsChecked == true
            });

            SaveStatusText.Text = "Salvo";
            if (_saveToastTimer == null)
            {
                _saveToastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
                _saveToastTimer.Tick += (_, _) =>
                {
                    SaveStatusText.Text = "";
                    _saveToastTimer.Stop();
                };
            }
            _saveToastTimer.Stop();
            _saveToastTimer.Start();
        }
        catch
        {
        }
    }

    private void SyncFromMain()
    {
        _syncing = true;
        try
        {
            var s = _main.GetSettingsValues();

            CrashInkMinSlider.Value = s.CrashInkMin;
            CrashInkMaxSlider.Value = s.CrashInkMax;
            CrashDeltaSlider.Value = s.CrashDelta;
            CrashStableSlider.Value = s.CrashStableFrames;
            CrashStableStrongSlider.Value = s.CrashStableFramesStrong;
            CrashCooldownSlider.Value = s.CrashCooldownSec;
            CrashRisingDeltaSlider.Value = s.CrashRisingDelta;

            MultJumpFactorSlider.Value = s.MultMaxJumpFactor;
            MultJumpMinSlider.Value = s.MultMaxJumpMin;
            MultJumpMaxSlider.Value = s.MultMaxJumpMax;
            MultMaxPerSecSlider.Value = s.MultMaxAdvancePerSec;
            MultUseTrackerCheck.IsChecked = s.MultUseTracker;
            MultUseAiSmoothCheck.IsChecked = s.MultUseAiSmooth;

            RefreshValuesText();
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RefreshValuesText()
    {
        CrashInkMinValue.Text = ((int)CrashInkMinSlider.Value).ToString();
        CrashInkMaxValue.Text = ((int)CrashInkMaxSlider.Value).ToString();
        CrashDeltaValue.Text = CrashDeltaSlider.Value.ToString("F3");
        CrashStableValue.Text = ((int)CrashStableSlider.Value).ToString();
        CrashStableStrongValue.Text = ((int)CrashStableStrongSlider.Value).ToString();
        CrashCooldownValue.Text = CrashCooldownSlider.Value.ToString("F1");
        CrashRisingDeltaValue.Text = CrashRisingDeltaSlider.Value.ToString("F2");

        MultJumpFactorValue.Text = MultJumpFactorSlider.Value.ToString("F3");
        MultJumpMinValue.Text = MultJumpMinSlider.Value.ToString("F2");
        MultJumpMaxValue.Text = MultJumpMaxSlider.Value.ToString("F2");
        MultMaxPerSecValue.Text = MultMaxPerSecSlider.Value.ToString("F2");
    }

    private void RefreshLive()
    {
        RefreshValuesText();

        var snap = _main.GetSettingsTuningSnapshot();

        CrashLiveText.Text =
            $"OCR: {snap.CrashOcr:F2}x\n" +
            $"Ink: {snap.CrashInk} | Digits: {snap.OrangeDigitsLikely}\n" +
            $"Estável: {snap.CrashStableCount} | Valor: {snap.CrashStableValue:F2}x\n" +
            $"Round: {(snap.RoundInProgress ? "ATIVO" : "PARADO")} | Reset: {snap.VisualResetDetected}";

        double diff = snap.MultProcessed - snap.MultOcr;
        MultLiveText.Text =
            $"OCR: {snap.MultOcr:F2}x\n" +
            $"Proc: {snap.MultProcessed:F2}x | Δ {diff:+0.00;-0.00;0.00}\n" +
            $"Ink: {snap.WhiteInk} | Digits: {snap.WhiteDigitsLikely}\n" +
            $"Round: {(snap.RoundInProgress ? "ATIVO" : "PARADO")}";
    }

    private void CrashInkMinSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashInkMin", e.NewValue);
    private void CrashInkMaxSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashInkMax", e.NewValue);
    private void CrashDeltaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashDelta", e.NewValue);
    private void CrashStableSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashStable", e.NewValue);
    private void CrashStableStrongSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashStableStrong", e.NewValue);
    private void CrashCooldownSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashCooldown", e.NewValue);
    private void CrashRisingDeltaSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("crashRisingDelta", e.NewValue);

    private void MultJumpFactorSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("multJumpFactor", e.NewValue);
    private void MultJumpMinSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("multJumpMin", e.NewValue);
    private void MultJumpMaxSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("multJumpMax", e.NewValue);
    private void MultMaxPerSecSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Set("multMaxAdvancePerSec", e.NewValue);

    private void MultUseTrackerCheck_Changed(object sender, RoutedEventArgs e) => Set("multUseTracker", MultUseTrackerCheck.IsChecked == true ? 1 : 0);
    private void MultUseAiSmoothCheck_Changed(object sender, RoutedEventArgs e) => Set("multUseAiSmooth", MultUseAiSmoothCheck.IsChecked == true ? 1 : 0);

    private void Set(string name, double value)
    {
        if (_syncing) return;
        _main.ApplySettingFromUi(name, value);
    }

    private void SettingsWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            _main.ApplySettingsBatch(new SettingsValues
            {
                CrashInkMin = (int)CrashInkMinSlider.Value,
                CrashDelta = CrashDeltaSlider.Value,
                CrashStableFrames = (int)CrashStableSlider.Value,
                CrashStableFramesStrong = (int)CrashStableStrongSlider.Value,
                CrashCooldownSec = CrashCooldownSlider.Value,
                CrashRisingDelta = CrashRisingDeltaSlider.Value,
                MultMaxJumpFactor = MultJumpFactorSlider.Value,
                MultMaxJumpMin = MultJumpMinSlider.Value,
                MultMaxJumpMax = MultJumpMaxSlider.Value,
                MultMaxAdvancePerSec = MultMaxPerSecSlider.Value,
                MultUseTracker = MultUseTrackerCheck.IsChecked == true,
                MultUseAiSmooth = MultUseAiSmoothCheck.IsChecked == true
            });
        }
        catch
        {
        }
    }

    private void CrashReset_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmReset("Crash Detector")) return;
        _main.ResetCrashDefaults();
        SyncFromMain();
    }

    private void MultReset_Click(object sender, RoutedEventArgs e)
    {
        if (!ConfirmReset("Multiplier")) return;
        _main.ResetMultiplierDefaults();
        SyncFromMain();
    }

    private static bool ConfirmReset(string module)
    {
        var r = System.Windows.MessageBox.Show($"Tem certeza que deseja resetar as configurações de \"{module}\" para os padrões?",
            "Confirmar reset", MessageBoxButton.YesNo, MessageBoxImage.Question);
        return r == System.Windows.MessageBoxResult.Yes;
    }
}
