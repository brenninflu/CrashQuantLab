﻿﻿﻿﻿﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Windows.Media.Imaging;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

using MediaBrushes = System.Windows.Media.Brushes;
using WpfPoint = System.Windows.Point;
using DrawingRectangle = System.Drawing.Rectangle;

using CrashQuantLab.Services;
using CrashQuantLab.AI;
using CrashQuantLab.Engine;
using CrashQuantLab.ML;
using CrashQuantLab.OCR;
using CrashQuantLab.Vision;
using CrashQuantLab.CV;
using CrashQuantLab.Audio;
using CrashQuantLab.Statistics;
using CrashQuantLab.BankManager;
using OpenCvSharp;
using CrashQuantLab.AI.Chat;

namespace CrashQuantLab;

public partial class MainWindow : System.Windows.Window
{
    private DispatcherTimer? _timer;

    private ScreenCaptureService _screen = new();
    private AutoMultiplierDetector _ocr = new();
    private AutoMultiplierDetector _ocrCrash = new();
    private AutoMultiplierDetector _ocrHistory = new();
    private MultiplierTracker _tracker = new();
    private CrashPredictorML _ml = new();
    private AdaptiveCrashAI _ai = new();
    private SelfLearningAI _selfAI = new();
    // ADICIONADO NO TOPO
    private AudioEventDetector _audio = new();
    private CrashProbabilityEngine _engine = new();
    private VolatilityAnalyzer _volatility = new();
    private RegimeDetector _regime = new();
    private CrashSpeedAnalyzer _speed = new();
    private PredictionHistory _predHistory = new();

    private RealTimeRiskEngine     _riskEngine     = new();
    private BankManager.BankManager _bankManager   = new(100.0, 2.0);
    private AutoCashoutController  _cashoutCtrl    = new();

    private bool   _betActive        = false;
    private double _betEntryMult     = 0;
    private double _betStake         = 0;
    private double _lastRecordedRisk = 0;

    private CasinoAdaptiveAI _casinoAI = new();
    private CrashTimingAI _crashTimingAI = new();
    private bool _roundWasActive = false;
    private ChatEngine _chatEngine;
    private string _llmBaseUrl = "";
    private string _llmApiKey = "";
    private string _llmModel = "";
    private string? _lastGamePngBase64 = null;
    private int _lastGameW = 0;
    private int _lastGameH = 0;
    private DateTime _lastGameSnapshotTime = DateTime.MinValue;
    private SettingsWindow? _settingsWindow;

    private string _lastAudioEvent = "";
    private List<CrashQuantLab.Audio.AudioEventData> _audioHistory = new();
    private double _audioNoiseFloor = 0;
    private int _audioNoiseSamples = 0;
    private double _audioAvgAmp = 0;
    private DateTime _audioBelowSince = DateTime.MinValue;
    private bool _audioMuted = false;
    private DateTime _lastMultChangeTime = DateTime.MinValue;
    private double _lastRawMultiplierSample = 0;
    private bool _multFreezeActive = false;
    private int _lastWhiteInk = 0;
    private DateTime _lastWhiteInkTime = DateTime.MinValue;
    private bool _visualResetDetected = false;
    private DateTime _visualResetTime = DateTime.MinValue;
    private DateTime _lastWeakCrashLogTime = DateTime.MinValue;
    private DateTime _lastRoundStartTime = DateTime.MinValue;
    private double _lastAcceptedRawMultiplier = 1.0;
    private List<string> _patterns = new();
    private List<bool> _recentSuccess = new();

    private List<double> _crashes = new();
    private List<double> _multiplierCrashes = new();
    private List<CrashTimeRecord> _crashTimeHistory = new();
    private List<double> _chart = new();
    private List<(double ocr, double real)> _trainingData = new();

    private Dictionary<string, int> _ocrMemory = new();

    private DrawingRectangle _multiplierArea = new(945, 425, 260, 150);
    private DrawingRectangle _crashArea = new(945, 425, 260, 150);
    private DrawingRectangle _gameArea = new(0, 0, 1200, 800);
    private DrawingRectangle _historyArea = new(0, 0, 1103, 43);

    private double _currentMultiplier = 1.0;
    private double _lastMultiplier = 1.0;

    private bool _processing = false;
    private bool _roundInProgress = false;

    private double _lastCrashDetected = 0;
    private bool _crashVisible = false;
    private double _lastStableCrash = 0;
    private int _crashStabilityCount = 0;
    private DateTime _lastCrashTime = DateTime.MinValue;
    private DateTime _lastRegistrationTime = DateTime.MinValue;

    private int _cfgCrashInkMin = 80;
    private int _cfgCrashInkMax = 1500;
    private double _cfgCrashDelta = 0.05;
    private int _cfgCrashStableFrames = 3;
    private int _cfgCrashStableFramesStrong = 2;
    private double _cfgCrashCooldownSec = 2.0;
    private double _cfgMultMaxJumpFactor = 0.08;
    private double _cfgMultMaxJumpMin = 0.30;
    private double _cfgMultMaxJumpMax = 3.0;
    private double _cfgCrashRisingDelta = 0.10;
    private bool _cfgMultUseTracker = false;
    private bool _cfgMultUseAiSmooth = true;
    private double _cfgMultMaxAdvancePerSec = 0;

    private int _lastCrashInk = 0;
    private double _lastCrashOcrValue = 0;
    private bool _lastOrangeDigitsLikely = false;
    private bool _lastWhiteDigitsLikely = false;
    private double _lastMultOcrValue = 0;
    private double _lastMultProcessedValue = 0;
    private DateTime _lastMultUpdateTimeUtc = DateTime.MinValue;

    public MainWindow()
    {
        InitializeComponent();
        LoadConfig();
        LoadHistory();
        _predHistory.Load();
        _chatEngine = ChatEngine.Create(_llmBaseUrl, _llmApiKey, _llmModel, _selfAI.Respond);

        // 🔊 AUDIO AI
        _audio.OnGameSound += OnAudioEvent;
        _audio.OnGameAudioEvent += OnAudioDataEvent;
        try { _audio.Start(); } catch { }

        Loaded += (s, e) => StartLoop();
    }

    private void StartLoop()
    {
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(30) // Mais rápido para tempo real
        };

        _timer.Tick += Tick;
        _timer.Start();
    }

    private async void Tick(object? sender, EventArgs e)
    {
        if (_processing) return;

        _processing = true;
        try { await Task.Run(ProcessFrame); } catch { }
        _processing = false;
    }

    private void ProcessFrame()
    {
        try
        {
            using var bmpMult = _screen.CaptureRegion(_multiplierArea);
            using var bmpCrash = _screen.CaptureRegion(_crashArea);
            using var bmpGame = _screen.CaptureRegion(_gameArea); 
            using var bmpHistory = _screen.CaptureRegion(_historyArea); 

            var matMult = OpenCvSharp.Extensions.BitmapConverter.ToMat(bmpMult);
            var matCrash = OpenCvSharp.Extensions.BitmapConverter.ToMat(bmpCrash);
            var matGame = OpenCvSharp.Extensions.BitmapConverter.ToMat(bmpGame);
            var matHistory = OpenCvSharp.Extensions.BitmapConverter.ToMat(bmpHistory);
            UpdateGameSnapshot(matGame);

            // ===== FILTRO BRANCO (MULTIPLIER) =====
            Mat whiteMask = new Mat();
            bool whiteDigitsLikely = false;
            if (!matMult.Empty())
            {
                var hsvMult = new Mat();
                Cv2.CvtColor(matMult, hsvMult, ColorConversionCodes.BGR2HSV);
                Scalar lowerWhite = new Scalar(0, 0, 200);
                Scalar upperWhite = new Scalar(180, 50, 255);
                Cv2.InRange(hsvMult, lowerWhite, upperWhite, whiteMask);

                var kernelMult = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(2, 2));
                Cv2.MorphologyEx(whiteMask, whiteMask, MorphTypes.Open, kernelMult);
                Cv2.MorphologyEx(whiteMask, whiteMask, MorphTypes.Close, kernelMult);

                int whiteInk = Cv2.CountNonZero(whiteMask);
                if (_lastWhiteInkTime == DateTime.MinValue)
                {
                    _lastWhiteInk = whiteInk;
                    _lastWhiteInkTime = DateTime.UtcNow;
                }
                else
                {
                    if (_lastWhiteInk > 120 && whiteInk < Math.Max(20, (int)(_lastWhiteInk * 0.2)))
                        _visualResetDetected = true;
                    _lastWhiteInk = whiteInk;
                    _lastWhiteInkTime = DateTime.UtcNow;
                }

                if (whiteInk > 80)
                {
                    Cv2.FindContours(whiteMask, out OpenCvSharp.Point[][] wContours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
                    if (wContours != null && wContours.Length > 0)
                    {
                        var wRect = wContours.Select(c => Cv2.BoundingRect(c)).OrderByDescending(r => r.Width * r.Height).First();
                        double wArea = Math.Max(1.0, wRect.Width * wRect.Height);
                        double wCov = wArea / Math.Max(1.0, whiteMask.Width * whiteMask.Height);
                        // Heurística: dígitos são retângulos médios, não tomam a tela toda
                        whiteDigitsLikely = wRect.Width >= 20 && wRect.Width <= 180 &&
                                            wRect.Height >= 16 && wRect.Height <= 140 &&
                                            wCov <= 0.50;
                    }
                }
            }
            _lastWhiteDigitsLikely = whiteDigitsLikely;

            // ===== FILTRO LARANJA (CRASH) =====
            Mat crashFiltered = new Mat();
            bool orangeDigitsLikely = false;
            if (!matCrash.Empty())
            {
                var hsv = new Mat();
                Cv2.CvtColor(matCrash, hsv, ColorConversionCodes.BGR2HSV);
                Scalar lower = new Scalar(0, 150, 150); // Ampliado (S: 180->150, V: 180->150)
                Scalar upper = new Scalar(25, 255, 255); // Ampliado (H: 22->25)
                var mask = new Mat();
                Cv2.InRange(hsv, lower, upper, mask);

                var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(2, 2));
                Cv2.MorphologyEx(mask, mask, MorphTypes.Open, kernel);
                Cv2.MorphologyEx(mask, mask, MorphTypes.Close, kernel);
                Cv2.BitwiseAnd(mask, mask, crashFiltered);

                int oInk = Cv2.CountNonZero(crashFiltered);
                if (oInk > 60)
                {
                    Cv2.FindContours(crashFiltered, out OpenCvSharp.Point[][] oContours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);
                    if (oContours != null && oContours.Length > 0)
                    {
                        var oRect = oContours.Select(c => Cv2.BoundingRect(c)).OrderByDescending(r => r.Width * r.Height).First();
                        double oArea = Math.Max(1.0, oRect.Width * oRect.Height);
                        double oCov = oArea / Math.Max(1.0, crashFiltered.Width * crashFiltered.Height);
                        // Dígitos laranjas do crash: retângulo moderado; evita pegar logo/banner
                        orangeDigitsLikely = oRect.Width >= 18 && oRect.Width <= 220 &&
                                             oRect.Height >= 16 && oRect.Height <= 140 &&
                                             oCov <= 0.40;
                    }
                }
            }
            _lastOrangeDigitsLikely = orangeDigitsLikely;
            _lastCrashInk = crashFiltered.Empty() ? 0 : Cv2.CountNonZero(crashFiltered);

            // ===== FILTRO BRANCO (HISTORICO) =====
            Mat histMask = new Mat();
            if (!matHistory.Empty())
            {
                var hsvHist = new Mat();
                Cv2.CvtColor(matHistory, hsvHist, ColorConversionCodes.BGR2HSV);
                // Filtro para isolar o texto branco independente do fundo (cinza, amarelo, vermelho)
                Scalar lowerWhiteHist = new Scalar(0, 0, 180);
                Scalar upperWhiteHist = new Scalar(180, 70, 255);
                Cv2.InRange(hsvHist, lowerWhiteHist, upperWhiteHist, histMask);

                var kernelHist = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(2, 2));
                Cv2.MorphologyEx(histMask, histMask, MorphTypes.Open, kernelHist);
                Cv2.MorphologyEx(histMask, histMask, MorphTypes.Close, kernelHist);
            }

            Dispatcher.Invoke(() =>
            {
                if (!whiteMask.Empty()) DebugFrame.Source = ConvertBitmap(whiteMask);
                if (!crashFiltered.Empty()) CrashFrame.Source = ConvertBitmap(crashFiltered);
                if (!matGame.Empty()) GameFrame.Source = ConvertBitmap(matGame);
                if (!histMask.Empty()) HistoryFrame.Source = ConvertBitmap(histMask); // 🔥 Agora mostra a máscara branca do histórico
            });

            // ===== OCR HISTORICO (UPGRADE) =====
            var currentHistory = _ocrHistory.DetectMulti(histMask); 
            var validatedHistory = _selfAI.ValidateHistorySequence(currentHistory);

            // 🔥 EXIBIÇÃO DO OCR DO HISTÓRICO NA NOVA CAIXA
            Dispatcher.Invoke(() =>
            {
                if (currentHistory.Count > 0)
                {
                    HistoryOcrDisplay.Text = string.Join(", ", currentHistory.Select(c => c.ToString("F2") + "x"));
                }
                else
                {
                    HistoryOcrDisplay.Text = "Aguardando leitura do histórico...";
                }
            });

           
            if (matMult.Empty()) return;

            // ===== MULTIPLIER (USANDO MÁSCARA BRANCA) =====
            double multOcr = NormalizeMultiplier(_ocr.DetectFromMask(whiteMask));
            _lastMultOcrValue = multOcr;
            double mult = multOcr;
            if (!whiteDigitsLikely || _lastWhiteInk < 60)
                mult = _currentMultiplier;
            double corrected = mult;
            string rawMult = _ocr.ReadRaw(matMult).ToLower();

           if (mult >= 1.01 && mult <= 100.00)
{
    corrected = NormalizeMultiplier(mult);

    // Heurística: se o multiplicador branco começou a subir, inicia rodada (sem registrar crash via multiplier)
    if (!_roundInProgress && mult > 1.10 && mult > _currentMultiplier + 0.02)
    {
        _roundInProgress = true;
        _crashVisible = false;
        _lastRoundStartTime = DateTime.Now;

        _crashStabilityCount = 0;
        _lastStableCrash = 0;
        _visualResetDetected = false;

        _riskEngine.StartRound();
        _betEntryMult = corrected;
        _betStake     = _bankManager.GetRecommendedStake();
        _betActive    = _betStake > 0;
    }

    DateTime nowT = DateTime.UtcNow;
    if (Math.Abs(mult - _lastRawMultiplierSample) > 0.001)
    {
        _lastRawMultiplierSample = mult;
        _lastMultChangeTime = nowT;
        _multFreezeActive = false;
    }
    else
    {
        if (_lastMultChangeTime != DateTime.MinValue && (nowT - _lastMultChangeTime).TotalMilliseconds > 300)
            _multFreezeActive = true;
    }

    // 🔥 RESET VISUAL DO MULTIPLICADOR (fim de rodada / início de nova tela)
    if (corrected <= 1.10 && _currentMultiplier > 1.50)
    {
        _visualResetDetected = true;
        _visualResetTime = DateTime.Now;
        _crashVisible = false;
        _currentMultiplier = corrected;
    }
    else
    {
        double maxJump = Math.Min(_cfgMultMaxJumpMax, Math.Max(_cfgMultMaxJumpMin, _currentMultiplier * _cfgMultMaxJumpFactor));
        double delta = corrected - _currentMultiplier;

        if (delta > maxJump)
            corrected = _currentMultiplier + maxJump;

        if (_roundInProgress && corrected < _currentMultiplier)
            corrected = _currentMultiplier;

        if (!IsReliable(corrected))
            corrected = _currentMultiplier;

        if (_cfgMultUseAiSmooth)
            corrected = SmoothWithAI(corrected);

        if (_multFreezeActive && _roundInProgress && _lastMultChangeTime != DateTime.MinValue &&
            (DateTime.UtcNow - _lastMultChangeTime).TotalMilliseconds > 800)
        {
            _currentMultiplier = NormalizeMultiplier(_currentMultiplier);
        }
        else if (corrected > _currentMultiplier)
        {
            _roundInProgress = true;
            double next = corrected;
            if (_cfgMultUseTracker)
            {
                next = NormalizeMultiplier(_tracker.Predict(corrected));
                if (next > corrected)
                    next = corrected;
            }

            DateTime nowU = DateTime.UtcNow;
            if (_lastMultUpdateTimeUtc != DateTime.MinValue && _cfgMultMaxAdvancePerSec > 0)
            {
                double dt = (nowU - _lastMultUpdateTimeUtc).TotalSeconds;
                double allowed = _cfgMultMaxAdvancePerSec * Math.Max(0, dt);
                if (next - _currentMultiplier > allowed)
                    next = _currentMultiplier + allowed;
            }
            _lastMultUpdateTimeUtc = nowU;
            _currentMultiplier = NormalizeMultiplier(next);
            _lastAcceptedRawMultiplier = mult;
        }
        _lastMultProcessedValue = _currentMultiplier;
    }
}

            // ===== EXIBIÇÃO INTELIGENTE (ENTRA / MULTIPLIER) =====
            Dispatcher.Invoke(() =>
            {
                // Se o OCR detecta "betano" ou não estamos em round e não tem crash visível, estamos na fase de apostas
                bool isBettingPhase = rawMult.Contains("betano") || (!_roundInProgress && !_crashVisible);

                if (isBettingPhase)
                {
                    var casinoDec = _casinoAI.Evaluate(_crashes);
                    string selfThought = _selfAI.Respond("betting phase");
                    var timingDec = _crashTimingAI.Evaluate();
                    
                    // Módulo 6: Integração Final (SelfLearningAI + CasinoAdaptiveAI)
                    AiLog.Text = casinoDec.FullLog + "\n\n" + selfThought;
                    AiLog.AppendText($"\n\nTIME AI: avg={timingDec.AvgSeconds:F1}s std={timingDec.StdSeconds:F1}s atual={timingDec.CurrentSeconds:F1}s desvio={timingDec.Deviation:F2} conf={timingDec.Confidence:P0} modo={timingDec.Mode} streak={timingDec.Streak} ação={timingDec.Action}");
                    
                    bool selfWantsToEnter = _selfAI.GetProbAbove(2.0) >= 50.0 && _selfAI.ShouldTrust();
                    bool finalShouldEnter = casinoDec.ShouldEnter || (selfWantsToEnter && casinoDec.Confidence > 40);
                    if (timingDec.ShouldInterfere)
                    {
                        if (timingDec.Strength == TimingInterferenceStrength.Strong && timingDec.Mode == CrashTimingMode.Fast)
                            finalShouldEnter = false;
                        else if (timingDec.Strength != TimingInterferenceStrength.None && timingDec.Mode == CrashTimingMode.Fast)
                            finalShouldEnter = finalShouldEnter && (timingDec.Confidence > 0.70);
                        else if (timingDec.Strength == TimingInterferenceStrength.Strong && timingDec.Mode == CrashTimingMode.Slow)
                            finalShouldEnter = finalShouldEnter || (timingDec.Confidence > 0.85);
                    }

                    if (finalShouldEnter)
                    {
                        double predictedTarget = _predHistory.AdjustPrediction(2.0);

                        // 🔥 EVITA SPAM DE PALPITE
                        if (!_roundInProgress)
                        {
                             _predHistory.AddPrediction(predictedTarget);
                        }

                        GameStatus.Text = "ENTRA";
                        GameStatus.Foreground = MediaBrushes.Lime;
                        AiDecision.Text = $"Confiança: {casinoDec.Confidence}% | {casinoDec.Regime}";
                    }
                    else
                    {
                        GameStatus.Text = "NAO ENTRA";
                        GameStatus.Foreground = MediaBrushes.Red;
                        AiDecision.Text = $"Aguardando melhor momento... ({casinoDec.Regime})";
                    }
                }
                        else
                        {
                         // Durante o round, mostra o multiplicador subindo
                         _currentMultiplier = NormalizeMultiplier(_currentMultiplier);
                                         GameStatus.Text = $"{_currentMultiplier:F2}x";


                                         GameStatus.Foreground = MediaBrushes.Lime;
                                         AiDecision.Text = "Rodada em curso...";
                }
            });

            // ===== RISCO EM TEMPO REAL =====
            double currentRisk = 0;
            CashoutDecision cashoutDec = CashoutDecision.Hold;

            if (_roundInProgress)
            {
                currentRisk = _riskEngine.Update(_currentMultiplier, _crashes);
                cashoutDec  = _cashoutCtrl.Evaluate(currentRisk, _currentMultiplier, _betEntryMult, _betActive);
                _lastRecordedRisk = currentRisk;
            }

            double entryConf = _cashoutCtrl.CalcEntryConfidence(_crashes, 2.0);

            Dispatcher.Invoke(() => UpdateBankUI(currentRisk, cashoutDec, entryConf));

            // ===== OCR CRASH (LARANJA) =====
            double crashValue = _ocrCrash.DetectCrash(crashFiltered);
            _lastCrashOcrValue = crashValue;

            // [M4] REGRA 7: PRIORIDADE VISUAL - Se OCR falha mas temos valor estável
            if (crashValue < 1.0 && _crashStabilityCount >= 2)
                crashValue = _lastStableCrash;

            // [M4] REGRA 1: VALIDAR RANGE (1.00 a 100.00)
            if (crashValue >= 1.0 && crashValue <= 100.0)
            {
                int crashInk = crashFiltered.Empty() ? 0 : Cv2.CountNonZero(crashFiltered);

                bool visualResetActive = _visualResetDetected && _visualResetTime != DateTime.MinValue &&
                                         (DateTime.Now - _visualResetTime).TotalSeconds <= 2.0;

                bool audioCrash = _lastAudioEvent.ToUpper() == "CRASH";
                bool multiplierStillRising = _roundInProgress && !visualResetActive && !audioCrash && mult > _currentMultiplier + _cfgCrashRisingDelta && mult > 1.15;

                if (multiplierStillRising)
                {
                    // ignora leitura laranja durante subida (evita "laranja" da UI virar crash)
                }
                else if ((!_lastOrangeDigitsLikely && _crashStabilityCount < 2) || (crashInk < _cfgCrashInkMin && _crashStabilityCount < 2) || (crashInk > _cfgCrashInkMax && _crashStabilityCount < 2))
                {
                    // ignora máscara fraca até ter alguma estabilidade
                }
                else
                {
                if (Math.Abs(crashValue - _lastStableCrash) <= _cfgCrashDelta)
                    _crashStabilityCount++;
                else
                {
                    _lastStableCrash = crashValue;
                    _crashStabilityCount = 1;
                }

                bool looksLikeNewCrash = (DateTime.Now - _lastRegistrationTime).TotalSeconds > _cfgCrashCooldownSec;
                bool contextConfirmed = _roundInProgress || audioCrash || visualResetActive;

                int requiredStable = (audioCrash || visualResetActive) ? _cfgCrashStableFramesStrong : _cfgCrashStableFrames;

                if (_crashStabilityCount >= requiredStable && looksLikeNewCrash && contextConfirmed)
                {
                    crashValue = _lastStableCrash;
                    double lastMultiplierBeforeCrash = _currentMultiplier;

                    _lastRegistrationTime = DateTime.Now;
                    _crashVisible = true;
                    _roundInProgress = false;
                    _currentMultiplier = 1.0;

                    double timeBetween = 0;
                    if (_lastCrashTime != DateTime.MinValue)
                        timeBetween = (DateTime.Now - _lastCrashTime).TotalSeconds;

                    _lastCrashTime = DateTime.Now;
                    _lastCrashDetected = crashValue;
                    _lastAudioEvent = "";

                    if (lastMultiplierBeforeCrash > 1.0)
                    {
                        _trainingData.Add((lastMultiplierBeforeCrash, crashValue));
                        if (_trainingData.Count > 10) _trainingData.RemoveAt(0);
                    }

                    if (RegisterCrash(crashValue))
                    {
                        RefineLastMultiplierCrash(crashValue);
                        _predHistory.ResolveLast(crashValue);
                        _ai.AddCrash(crashValue);
                        _ml.AddCrash(crashValue);
                        _selfAI.AddCrash(crashValue, timeBetween);
                        _casinoAI.AddCrash(crashValue, _crashes);

                        if (_betActive)
                        {
                            bool wonBet = crashValue >= _betEntryMult;
                            if (wonBet)
                                _bankManager.RecordWin(_betStake, Math.Min(crashValue, lastMultiplierBeforeCrash));
                            else
                                _bankManager.RecordLoss(_betStake);

                            OutcomeType outcomeType;
                            if (!wonBet)
                                outcomeType = OutcomeType.LateCashout;
                            else if (_lastRecordedRisk < 30)
                                outcomeType = OutcomeType.EarlyCashout;
                            else
                                outcomeType = OutcomeType.Success;

                            _cashoutCtrl.RecordOutcome(new CashoutOutcome
                            {
                                Type = outcomeType,
                                MultiplierExit = lastMultiplierBeforeCrash,
                                CrashMultiplier = crashValue,
                                Profit = wonBet ? _betStake * (crashValue - 1) : -_betStake
                            });

                            _betActive = false;
                        }

                        double avg10 = _crashes.TakeLast(10).DefaultIfEmpty(1).Average();
                        double avg20 = _crashes.TakeLast(20).DefaultIfEmpty(1).Average();

                        double chanceLow = _crashes.Count(c => c < 2) / (double)Math.Max(1, _crashes.Count);
                        double chanceMid = _crashes.Count(c => c >= 2 && c < 5) / (double)Math.Max(1, _crashes.Count);
                        double chanceHigh = _crashes.Count(c => c >= 5) / (double)Math.Max(1, _crashes.Count);

                        Dispatcher.Invoke(() =>
                        {
                            string summary = $"ULTIMO CRASH: {crashValue:F2}x\n" +
                                             $"Intervalo: {timeBetween:F1}s\n\n" +
                                             $"MEDIAS RECENTES:\n   10r: {avg10:F2}x | 20r: {avg20:F2}x\n\n" +
                                             $"PROBABILIDADES:\n   <2x: {(chanceLow * 100):F0}%\n   2x-5x: {(chanceMid * 100):F0}%\n   >5x: {(chanceHigh * 100):F0}%";
                            summary += "\n\n" + _predHistory.GetSummary();

                            AiLog.Text = summary;
                            AiDecision.Text = $"Crash detectado: {crashValue:F2}x";
                        });

                        _chart.Clear();
                    }

                    _visualResetDetected = false;
                    _visualResetTime = DateTime.MinValue;
                }
                }
            }
            else
            {
                // [M4] REGRA 8: CORREÇÃO DE PERDA DE CRASH (FALLBACK)
                if (_crashVisible)
                {
                    _crashVisible = false;
                    _ocrMemory.Clear();
                }
                else if (_visualResetDetected && _visualResetTime != DateTime.MinValue &&
                         (DateTime.Now - _visualResetTime).TotalSeconds > 2.0)
                {
                    _visualResetDetected = false;
                    _visualResetTime = DateTime.MinValue;
                    _roundInProgress = false;
                }
                else if (_roundWasActive && !_roundInProgress && _lastMultiplier > 1.10)
                {
                    double fallback = _lastMultiplier;
                    bool looksNew = (DateTime.Now - _lastRegistrationTime).TotalSeconds > 4;
                    if (looksNew && fallback >= 1.0 && fallback <= 100.0)
                    {
                        // Ignora fallback do multiplier para não poluir análise/IA
                    }
                }
            }

            _roundWasActive = _roundInProgress;

            UpdateChart(_currentMultiplier);
            _lastMultiplier = _currentMultiplier;

            // ===== IA CONTÍNUA (DURANTE O ROUND) =====
            if (_crashes.Count > 10 && _roundInProgress)
            {
                var    casinoDec   = _casinoAI.Evaluate(_crashes);
                string selfThought = _selfAI.Respond("analyze round");

                Dispatcher.Invoke(() =>
                {
                    AiLog.Text = casinoDec.FullLog + "\n\n" + selfThought;

                    if (_casinoAI.Regime.ShiftAge > 0)
                        AiDecision.Text = "MUDANÇA DE REGIME!";
                });
            }
        }
        catch { }
    }

    // =============================
    // HISTÓRICO
    // =============================
    private bool RegisterCrash(double v)
    {
        try
        {
            double value = Math.Round(v, 2, MidpointRounding.AwayFromZero);

            // 🔥 EVITA DUPLICADOS (Segurança extra) — compara por valor arredondado (2 casas)
            if (_crashes.Count > 0 && _crashes.TakeLast(5).Any(c => Math.Round(c, 2, MidpointRounding.AwayFromZero) == value))
                return false;

            _crashes.Add(value);
            _lastRegistrationTime = DateTime.Now; // Atualiza o cooldown global
            
            _engine.AddCrash(value); // 🔥 Atualiza o motor de probabilidade
            SaveHistory(); // Usa o método padrão de salvamento

            double secondsSinceLast = 0;
            if (_crashTimeHistory.Count > 0 && _crashTimeHistory[^1].TimestampUtc != DateTime.MinValue)
                secondsSinceLast = (DateTime.UtcNow - _crashTimeHistory[^1].TimestampUtc).TotalSeconds;

            var rec = new CrashTimeRecord
            {
                CrashValue = value,
                TimestampUtc = DateTime.UtcNow,
                SecondsSinceLastCrash = secondsSinceLast
            };
            _crashTimeHistory.Add(rec);
            if (_crashTimeHistory.Count > 2000)
                _crashTimeHistory.RemoveRange(0, _crashTimeHistory.Count - 2000);
            SaveTimedHistory();
            _crashTimingAI.Add(value, rec.TimestampUtc, rec.SecondsSinceLastCrash);

            Dispatcher.Invoke(() =>
                HistoryList.Items.Insert(0, value.ToString("F2") + "x"));

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void LoadHistory()
    {
        if (!File.Exists("history_full.json"))
            File.WriteAllText("history_full.json", "[]");

        _crashes = JsonSerializer.Deserialize<List<double>>(File.ReadAllText("history_full.json")) ?? new();

        if (!File.Exists("history_timed.json"))
            File.WriteAllText("history_timed.json", "[]");

        _crashTimeHistory = JsonSerializer.Deserialize<List<CrashTimeRecord>>(File.ReadAllText("history_timed.json")) ?? new();
        _crashTimingAI.Bootstrap(_crashTimeHistory);

        foreach (var c in _crashes)
        {
            _selfAI.AddCrash(c, 0);
            _engine.AddCrash(c);
        }

        _selfAI.BootstrapHistory(_crashes);
        _casinoAI.Bootstrap(_crashes);

        foreach (var c in _crashes.TakeLast(50).Reverse())
            HistoryList.Items.Add(c.ToString("F2") + "x");
    }

    // =============================
    // CONFIG
    // =============================
    private void SaveConfig()
    {
        var cfg = new AppConfig
        {
            MultX = _multiplierArea.X,
            MultY = _multiplierArea.Y,
            MultW = _multiplierArea.Width,
            MultH = _multiplierArea.Height,
            CrashX = _crashArea.X,
            CrashY = _crashArea.Y,
            CrashW = _crashArea.Width,
            CrashH = _crashArea.Height,
            GameX = _gameArea.X,
            GameY = _gameArea.Y,
            GameW = _gameArea.Width,
            GameH = _gameArea.Height,
            HistX = _historyArea.X,
            HistY = _historyArea.Y,
            HistW = _historyArea.Width,
            HistH = _historyArea.Height,
            LlmBaseUrl = _llmBaseUrl,
            LlmApiKey = _llmApiKey,
            LlmModel = _llmModel,
            CrashInkMin = _cfgCrashInkMin,
            CrashInkMax = _cfgCrashInkMax,
            CrashDelta = _cfgCrashDelta,
            CrashStableFrames = _cfgCrashStableFrames,
            CrashStableFramesStrong = _cfgCrashStableFramesStrong,
            CrashCooldownSec = _cfgCrashCooldownSec,
            MultMaxJumpFactor = _cfgMultMaxJumpFactor,
            MultMaxJumpMin = _cfgMultMaxJumpMin,
            MultMaxJumpMax = _cfgMultMaxJumpMax,
            CrashRisingDelta = _cfgCrashRisingDelta,
            MultUseTracker = _cfgMultUseTracker,
            MultUseAiSmooth = _cfgMultUseAiSmooth,
            MultMaxAdvancePerSec = _cfgMultMaxAdvancePerSec
        };

        string localPath = GetLocalConfigFilePath();
        WriteConfig(localPath, cfg);

        string legacyPath = GetLegacyConfigFilePath();
        try
        {
            WriteConfig(legacyPath, cfg);
        }
        catch
        {
        }
    }

    private void LoadConfig()
    {
        string localPath = GetLocalConfigFilePath();
        string legacyPath = GetLegacyConfigFilePath();
        string? path = SelectConfigFileToLoad(localPath, legacyPath);
        if (path == null)
            return;

        var cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path));
        if (cfg == null) return;

        if (cfg.MultW > 0) _multiplierArea = new DrawingRectangle(cfg.MultX, cfg.MultY, cfg.MultW, cfg.MultH);
        if (cfg.CrashW > 0) _crashArea = new DrawingRectangle(cfg.CrashX, cfg.CrashY, cfg.CrashW, cfg.CrashH);
        if (cfg.GameW > 0) _gameArea = new DrawingRectangle(cfg.GameX, cfg.GameY, cfg.GameW, cfg.GameH);
        if (cfg.HistW > 0) _historyArea = new DrawingRectangle(cfg.HistX, cfg.HistY, cfg.HistW, cfg.HistH);

        _llmBaseUrl = cfg.LlmBaseUrl ?? "";
        _llmApiKey  = cfg.LlmApiKey ?? "";
        _llmModel   = cfg.LlmModel ?? "";

        if (cfg.CrashInkMin.HasValue) _cfgCrashInkMin = (int)Math.Max(0, Math.Min(5000, cfg.CrashInkMin.Value));
        if (cfg.CrashInkMax.HasValue) _cfgCrashInkMax = (int)Math.Max(50, Math.Min(20000, cfg.CrashInkMax.Value));
        if (cfg.CrashDelta.HasValue) _cfgCrashDelta = Math.Max(0.001, Math.Min(1.0, cfg.CrashDelta.Value));
        if (cfg.CrashStableFrames.HasValue) _cfgCrashStableFrames = (int)Math.Max(1, Math.Min(12, cfg.CrashStableFrames.Value));
        if (cfg.CrashStableFramesStrong.HasValue) _cfgCrashStableFramesStrong = (int)Math.Max(1, Math.Min(12, cfg.CrashStableFramesStrong.Value));
        if (cfg.CrashCooldownSec.HasValue) _cfgCrashCooldownSec = Math.Max(0.2, Math.Min(10.0, cfg.CrashCooldownSec.Value));
        if (cfg.MultMaxJumpFactor.HasValue) _cfgMultMaxJumpFactor = Math.Max(0.001, Math.Min(1.0, cfg.MultMaxJumpFactor.Value));
        if (cfg.MultMaxJumpMin.HasValue) _cfgMultMaxJumpMin = Math.Max(0.01, Math.Min(50.0, cfg.MultMaxJumpMin.Value));
        if (cfg.MultMaxJumpMax.HasValue) _cfgMultMaxJumpMax = Math.Max(0.05, Math.Min(200.0, cfg.MultMaxJumpMax.Value));
        if (cfg.CrashRisingDelta.HasValue) _cfgCrashRisingDelta = Math.Max(0.01, Math.Min(2.0, cfg.CrashRisingDelta.Value));

        if (cfg.MultUseTracker.HasValue) _cfgMultUseTracker = cfg.MultUseTracker.Value;
        if (cfg.MultUseAiSmooth.HasValue) _cfgMultUseAiSmooth = cfg.MultUseAiSmooth.Value;
        if (cfg.MultMaxAdvancePerSec.HasValue) _cfgMultMaxAdvancePerSec = Math.Max(0.0, Math.Min(200.0, cfg.MultMaxAdvancePerSec.Value));
    }

    private static string GetLocalConfigFilePath()
    {
        string dir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CrashQuantLab");
        return System.IO.Path.Combine(dir, "config.json");
    }

    private static string GetLegacyConfigFilePath()
    {
        return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
    }

    private static void WriteConfig(string path, AppConfig cfg)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(cfg, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string? SelectConfigFileToLoad(string localPath, string legacyPath)
    {
        bool hasLocal = File.Exists(localPath);
        bool hasLegacy = File.Exists(legacyPath);
        if (!hasLocal && !hasLegacy) return null;
        if (hasLocal && !hasLegacy) return localPath;
        if (!hasLocal && hasLegacy) return legacyPath;

        DateTime l1 = File.GetLastWriteTimeUtc(localPath);
        DateTime l2 = File.GetLastWriteTimeUtc(legacyPath);
        return l1 >= l2 ? localPath : legacyPath;
    }

    private BitmapSource ConvertBitmap(Mat m)
    {
        using var bmp = OpenCvSharp.Extensions.BitmapConverter.ToBitmap(m);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
        ms.Position = 0;

        BitmapImage img = new();
        img.BeginInit();
        img.StreamSource = ms;
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.EndInit();

        return img;
    }


      
    // =============================
    // CHART
    // =============================
    private void UpdateChart(double value)
    {
        _chart.Add(value);
        if (_chart.Count > 100) _chart.RemoveAt(0);

        Dispatcher.Invoke(() =>
        {
            ChartCanvas.Children.Clear();
            if (_chart.Count < 2) return;

            var line = new Polyline
            {
                Stroke = MediaBrushes.Lime,
                StrokeThickness = 2
            };

            double max = _chart.Max();

            for (int i = 0; i < _chart.Count; i++)
            {
                double x = i * (ChartCanvas.ActualWidth / _chart.Count);
                double y = ChartCanvas.ActualHeight - (_chart[i] / max) * ChartCanvas.ActualHeight;
                line.Points.Add(new WpfPoint(x, y));
            }

            ChartCanvas.Children.Add(line);
        });
    }

    // =============================
    // CONTROLES (FIX BUILD)
    // =============================
    // (AGORA COM TODA SUA LÓGICA ORIGINAL + CORREÇÕES)

private WpfPoint _dragStart;
private string _activeAreaKey = "";
private AreaEditMode _areaEditMode = AreaEditMode.None;
private ResizeEdge _resizeEdge = ResizeEdge.None;

private enum AreaEditMode
{
    None,
    Move,
    Resize
}

[Flags]
private enum ResizeEdge
{
    None   = 0,
    Left   = 1,
    Top    = 2,
    Right  = 4,
    Bottom = 8
}

// ===== ZOOM =====
public void ZoomInMultiplier(object s, RoutedEventArgs e)
{
    _multiplierArea.Width += 20;
    _multiplierArea.Height += 10;
    SaveConfig();
}

public void ZoomOutMultiplier(object s, RoutedEventArgs e)
{
    _multiplierArea.Width -= 20;
    _multiplierArea.Height -= 10;
    SaveConfig();
}

public void ZoomInCrash(object s, RoutedEventArgs e)
{
    _crashArea.Width += 20;
    _crashArea.Height += 10;
    SaveConfig();
}

public void ZoomOutCrash(object s, RoutedEventArgs e)
{
    _crashArea.Width -= 20;
    _crashArea.Height -= 10;
    SaveConfig();
}

public void ZoomInGame(object s, RoutedEventArgs e)
{
    _gameArea.Width += 40;
    _gameArea.Height += 20;
    SaveConfig();
}

public void ZoomOutGame(object s, RoutedEventArgs e)
{
    _gameArea.Width -= 40;
    _gameArea.Height -= 20;
    SaveConfig();
}

public void ZoomInHistory(object s, RoutedEventArgs e)
{
    _historyArea.Width += 100;
    _historyArea.Height += 4;
    SaveConfig();
}

public void ZoomOutHistory(object s, RoutedEventArgs e)
{
    if (_historyArea.Width > 100 && _historyArea.Height > 10)
    {
        _historyArea.Width -= 100;
        _historyArea.Height -= 4;
        SaveConfig();
    }
}

// ===== DRAG MULTIPLIER =====
public void StartDrawMultiplier(object s, MouseButtonEventArgs e)
{
    BeginAreaEdit("mult", DebugFrame, e);
}

public void DrawingMultiplier(object s, System.Windows.Input.MouseEventArgs e)
{
    ContinueAreaEdit("mult", DebugFrame, e);
}

public void EndDrawMultiplier(object s, MouseButtonEventArgs e)
{
    EndAreaEdit(DebugFrame);
}

// ===== DRAG CRASH =====
public void StartDrawCrash(object s, MouseButtonEventArgs e)
{
    BeginAreaEdit("crash", CrashFrame, e);
}

public void DrawingCrash(object s, System.Windows.Input.MouseEventArgs e)
{
    ContinueAreaEdit("crash", CrashFrame, e);
}

public void EndDrawCrash(object s, MouseButtonEventArgs e)
{
    EndAreaEdit(CrashFrame);
}

// ===== DRAG GAME =====
public void StartDrawGame(object s, MouseButtonEventArgs e)
{
    BeginAreaEdit("game", GameFrame, e);
}

public void DrawingGame(object s, System.Windows.Input.MouseEventArgs e)
{
    ContinueAreaEdit("game", GameFrame, e);
}

public void EndDrawGame(object s, MouseButtonEventArgs e)
{
    EndAreaEdit(GameFrame);
}

// ===== DRAG HISTORY =====
public void StartDrawHistory(object s, MouseButtonEventArgs e)
{
    BeginAreaEdit("hist", HistoryFrame, e);
}

public void DrawingHistory(object s, System.Windows.Input.MouseEventArgs e)
{
    ContinueAreaEdit("hist", HistoryFrame, e);
}

public void EndDrawHistory(object s, MouseButtonEventArgs e)
{
    EndAreaEdit(HistoryFrame);
}

private void BeginAreaEdit(string key, System.Windows.Controls.Image img, MouseButtonEventArgs e)
{
    _activeAreaKey = key;
    _dragStart = e.GetPosition(img);

    var edge = HitTestEdges(img, _dragStart);

    bool resizeIntent =
        edge != ResizeEdge.None ||
        e.ChangedButton == MouseButton.Right ||
        Keyboard.IsKeyDown(Key.LeftShift) ||
        Keyboard.IsKeyDown(Key.RightShift);

    _areaEditMode = resizeIntent ? AreaEditMode.Resize : AreaEditMode.Move;
    _resizeEdge = edge != ResizeEdge.None ? edge : (ResizeEdge.Right | ResizeEdge.Bottom);

    img.CaptureMouse();
    e.Handled = true;
}

private void ContinueAreaEdit(string key, System.Windows.Controls.Image img, System.Windows.Input.MouseEventArgs e)
{
    var pos = e.GetPosition(img);

    if (_areaEditMode == AreaEditMode.None)
    {
        var hoverEdge = HitTestEdges(img, pos);
        img.Cursor = CursorFromEdge(hoverEdge);
        return;
    }

    if (_activeAreaKey != key) return;

    var rect = GetAreaRect(key);

    double scaleX = rect.Width  / Math.Max(1.0, img.ActualWidth);
    double scaleY = rect.Height / Math.Max(1.0, img.ActualHeight);
    int dx = (int)Math.Round((pos.X - _dragStart.X) * scaleX);
    int dy = (int)Math.Round((pos.Y - _dragStart.Y) * scaleY);

    if (_areaEditMode == AreaEditMode.Move)
    {
        rect.X += dx;
        rect.Y += dy;
    }
    else
    {
        ApplyResize(ref rect, dx, dy, key);
    }

    SetAreaRect(key, rect);
    _dragStart = pos;
    SaveConfig();
    e.Handled = true;
}

private void EndAreaEdit(System.Windows.Controls.Image img)
{
    _areaEditMode = AreaEditMode.None;
    _resizeEdge = ResizeEdge.None;
    _activeAreaKey = "";
    img.ReleaseMouseCapture();
}

private ResizeEdge HitTestEdges(System.Windows.Controls.Image img, WpfPoint pos)
{
    double tol = 32;
    double w = Math.Max(1.0, img.ActualWidth);
    double h = Math.Max(1.0, img.ActualHeight);

    ResizeEdge edge = ResizeEdge.None;
    if (pos.X <= tol) edge |= ResizeEdge.Left;
    if (pos.X >= w - tol) edge |= ResizeEdge.Right;
    if (pos.Y <= tol) edge |= ResizeEdge.Top;
    if (pos.Y >= h - tol) edge |= ResizeEdge.Bottom;
    return edge;
}

private static System.Windows.Input.Cursor CursorFromEdge(ResizeEdge edge)
{
    if (edge == ResizeEdge.None) return System.Windows.Input.Cursors.Arrow;

    bool left   = (edge & ResizeEdge.Left) != 0;
    bool right  = (edge & ResizeEdge.Right) != 0;
    bool top    = (edge & ResizeEdge.Top) != 0;
    bool bottom = (edge & ResizeEdge.Bottom) != 0;

    if ((left || right) && (top || bottom)) return System.Windows.Input.Cursors.SizeNWSE;
    if (left || right) return System.Windows.Input.Cursors.SizeWE;
    if (top || bottom) return System.Windows.Input.Cursors.SizeNS;
    return System.Windows.Input.Cursors.Arrow;
}

private DrawingRectangle GetAreaRect(string key)
{
    return key switch
    {
        "mult" => _multiplierArea,
        "crash" => _crashArea,
        "game" => _gameArea,
        "hist" => _historyArea,
        _ => _multiplierArea
    };
}

private void SetAreaRect(string key, DrawingRectangle rect)
{
    switch (key)
    {
        case "mult": _multiplierArea = rect; break;
        case "crash": _crashArea = rect; break;
        case "game": _gameArea = rect; break;
        case "hist": _historyArea = rect; break;
    }
}

private void ApplyResize(ref DrawingRectangle rect, int dx, int dy, string key)
{
    int minW = key == "hist" ? 300 : 80;
    int minH = key == "hist" ? 20 : 40;

    if ((_resizeEdge & ResizeEdge.Left) != 0)
    {
        rect.X += dx;
        rect.Width -= dx;
    }
    if ((_resizeEdge & ResizeEdge.Right) != 0)
    {
        rect.Width += dx;
    }
    if ((_resizeEdge & ResizeEdge.Top) != 0)
    {
        rect.Y += dy;
        rect.Height -= dy;
    }
    if ((_resizeEdge & ResizeEdge.Bottom) != 0)
    {
        rect.Height += dy;
    }

    if (rect.Width < minW) rect.Width = minW;
    if (rect.Height < minH) rect.Height = minH;
}

// ===== LIMPAR HISTÓRICO =====
public void ClearHistory(object sender, RoutedEventArgs e)
{
    _crashes.Clear();
    SaveHistory();

    Dispatcher.Invoke(() =>
    {
        HistoryList.Items.Clear();
    });
}

// ===== INPUT FOCO =====
public void AiInput_GotFocus(object sender, RoutedEventArgs e)
{
    if (AiInput.Text.Contains("Digite"))
    {
        AiInput.Text = "";
        AiInput.Foreground = MediaBrushes.White;
    }
}

public void AiInput_LostFocus(object sender, RoutedEventArgs e)
{
    if (string.IsNullOrWhiteSpace(AiInput.Text))
    {
        AiInput.Text = "Digite aqui para falar com a IA...";
        AiInput.Foreground = MediaBrushes.Gray;
    }
}

// ===== INPUT MANUAL + IA =====
public void SendToAI(object sender, RoutedEventArgs e)
{
    var input = AiInput.Text;
    
    if (string.IsNullOrWhiteSpace(input))
        return;

    if (TryHandleNaturalDeleteCommand(input, out string delReply))
    {
        AiChatHistory.AppendText($"Você: {input}\n");
        AiChatHistory.AppendText($"IA: {delReply}\n\n");
        AiChatHistory.ScrollToEnd();
        AiInput.Clear();
        AiInput.Focus();
        return;
    }

    if (TryHandleChatCommand(input, out string commandReply))
    {
        AiChatHistory.AppendText($"Você: {input}\n");
        AiChatHistory.AppendText($"IA: {commandReply}\n\n");
        AiChatHistory.ScrollToEnd();
        AiInput.Clear();
        AiInput.Focus();
        return;
    }

    string clean = input.ToLower()
        .Replace("x", "")
        .Replace(",", ".")
        .Trim();

    // ===== CONFIGURA BANCA =====
    if (clean.StartsWith("banca ") || clean.StartsWith("balance "))
    {
        string numStr = clean.Split(' ').LastOrDefault() ?? "";
        if (double.TryParse(numStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double newBalance) && newBalance > 0)
        {
            _bankManager.UpdateBalance(newBalance);
            AiChatHistory.AppendText($"Banca definida: R$ {newBalance:F2}\n");
            AiInput.Clear();
            return;
        }
    }

    if (clean.StartsWith("stake ") || clean.StartsWith("aposta "))
    {
        string numStr = clean.Split(' ').LastOrDefault() ?? "";
        if (double.TryParse(numStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double newStake) && newStake > 0)
        {
            _bankManager.UpdateBaseStake(newStake);
            AiChatHistory.AppendText($"Stake base definido: R$ {newStake:F2}\n");
            AiInput.Clear();
            return;
        }
    }

    // ===== TENTA INTERPRETAR COMO CRASH =====
    if (double.TryParse(clean,
             System.Globalization.NumberStyles.Any,
             System.Globalization.CultureInfo.InvariantCulture,
             out double crashManual))
    {
        if (crashManual >= 1 && crashManual <= 100)
        {
            _trainingData.Add((_currentMultiplier, crashManual));
            
            double timeBetween = 0;
            if (_lastCrashTime != DateTime.MinValue)
                timeBetween = (DateTime.Now - _lastCrashTime).TotalSeconds;

            _lastCrashTime = DateTime.Now;

            RegisterCrash(crashManual);

            _ai.AddCrash(crashManual);
            _ml.AddCrash(crashManual);
            _selfAI.AddCrash(crashManual, timeBetween);

            _selfAI.Respond($"crash manual {crashManual} tempo {timeBetween:F2}");

            AiChatHistory.AppendText($"💥 Manual: {crashManual:F2}x\n\n");

            AiInput.Clear();
            return;
        }
    }

    // ===== CHAT NORMAL =====
    AiChatHistory.AppendText($"Você: {input}\n");
    AiInput.Clear();
    AiInput.Focus();

    _ = RespondToChatAsync(input);
}

private bool TryHandleChatCommand(string input, out string reply)
{
    reply = "";
    string t = (input ?? "").Trim();
    if (t.Length == 0) return false;

    if (!t.StartsWith("/"))
        return false;

    string[] parts = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    string cmd = parts[0].ToLowerInvariant();

    if (cmd is "/help" or "/ajuda")
    {
        reply =
            "Comandos:\n" +
            "/status\n" +
            "/diag crash | /diag mult | /diag audio\n" +
            "/get\n" +
            "/set <nome> <valor>\n" +
            "/del <valor>  (ex: /del 32.00)\n" +
            "Ex: /set crashInkMin 70";
        return true;
    }

    if (cmd is "/status")
    {
        reply =
            $"Agora: mult {_currentMultiplier:F2}x | round {(_roundInProgress ? "ATIVO" : "PARADO")} | lastCrash {_lastCrashDetected:F2}x\n" +
            $"OCR: whiteInk {_lastWhiteInk} whiteOk {_lastWhiteDigitsLikely} | crashInk {_lastCrashInk} orangeOk {_lastOrangeDigitsLikely}\n" +
            $"CrashState: stable {_crashStabilityCount} lastStable {_lastStableCrash:F2}x";
        return true;
    }

    if (cmd is "/diag" or "/diagnostico" or "/diagnóstico")
    {
        string topic = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "crash";
        AppendDiagnostics(topic);
        reply = "Diagnóstico enviado para a caixa 'Pensamento da IA'.";
        return true;
    }

    if (cmd is "/del" or "/delete" or "/excluir" or "/remover")
    {
        if (parts.Length < 2)
        {
            reply = "Use: /del <valor>. Ex: /del 32.00";
            return true;
        }
        if (!TryParseCrashValue(parts[1], out double target))
        {
            reply = "Valor inválido. Ex: 32,00x ou 32.00";
            return true;
        }
        reply = DeleteCrashFromHistory(target);
        return true;
    }

    if (cmd is "/get")
    {
        reply = GetSettingsSummary();
        return true;
    }

    if (cmd is "/set" && parts.Length >= 3)
    {
        string name = parts[1].ToLowerInvariant();
        string valueStr = parts[2].Replace(",", ".");

        if (!double.TryParse(valueStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double dv))
        {
            reply = "Valor inválido.";
            return true;
        }

        bool ok = ApplySetting(name, dv, out string msg);
        reply = ok ? msg : msg;
        return true;
    }

    reply = "Comando não reconhecido. Use /help.";
    return true;
}

private bool TryHandleNaturalDeleteCommand(string input, out string reply)
{
    reply = "";
    string s = (input ?? "").Trim().ToLowerInvariant();
    if (s.Length == 0) return false;

    if (s.Contains("exclui") || s.Contains("excluir") || s.Contains("remover") || s.Contains("apagar") || s.Contains("delete") || s.Contains("del"))
    {
        // tenta extrair número (suporta vírgula/ponto e sufixo x)
        var m = System.Text.RegularExpressions.Regex.Match(s, @"(\d{1,3}(?:[.,]\d{1,2})?)\s*x?");
        if (m.Success && TryParseCrashValue(m.Groups[1].Value, out double target))
        {
            reply = DeleteCrashFromHistory(target);
            return true;
        }
    }
    return false;
}

private static bool TryParseCrashValue(string token, out double value)
{
    value = 0;
    if (string.IsNullOrWhiteSpace(token)) return false;
    var norm = token.Trim().Replace("x", "", StringComparison.OrdinalIgnoreCase).Replace(",", ".").Trim();
    return double.TryParse(norm, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out value);
}

private string DeleteCrashFromHistory(double target)
{
    double value = Math.Round(target, 2, MidpointRounding.AwayFromZero);
    int n = _crashes.Count;
    if (n == 0) return "Histórico vazio.";

    int searchCount = Math.Min(5, n);
    int removeIndex = -1;
    for (int i = n - 1; i >= n - searchCount; i--)
    {
        if (Math.Round(_crashes[i], 2, MidpointRounding.AwayFromZero) == value)
        {
            removeIndex = i;
            break;
        }
    }

    if (removeIndex == -1)
        return $"Não encontrei {value:F2}x nos últimos {searchCount} registros.";

    _crashes.RemoveAt(removeIndex);
    SaveHistory();
    RefreshHistoryUI();

    // Remover também no histórico temporizado, se tamanhos baterem
    if (_crashTimeHistory.Count >= removeIndex + 1)
    {
        // tenta remover o registro correspondente pelo índice relativo ao final
        int timedRemoveIndex = _crashTimeHistory.Count - (n - removeIndex);
        if (timedRemoveIndex >= 0 && timedRemoveIndex < _crashTimeHistory.Count)
            _crashTimeHistory.RemoveAt(timedRemoveIndex);
        SaveTimedHistory();
    }

    return $"Removido {value:F2}x do histórico.";
}

private void RefreshHistoryUI()
{
    Dispatcher.Invoke(() =>
    {
        HistoryList.Items.Clear();
        for (int i = _crashes.Count - 1; i >= 0; i--)
            HistoryList.Items.Insert(0, _crashes[i].ToString("F2") + "x");
    });
}

private void AppendDiagnostics(string topic)
{
    Dispatcher.Invoke(() =>
    {
        AiLog.AppendText("\n\nDIAGNÓSTICO (" + topic + ")\n");
        AiLog.AppendText("mult=" + _currentMultiplier.ToString("F2") + "x round=" + (_roundInProgress ? "ATIVO" : "PARADO") + "\n");
        AiLog.AppendText("lastCrash=" + _lastCrashDetected.ToString("F2") + "x stableCount=" + _crashStabilityCount + " lastStable=" + _lastStableCrash.ToString("F2") + "x\n");
        AiLog.AppendText("whiteInk=" + _lastWhiteInk + " whiteOk=" + _lastWhiteDigitsLikely + " rawWhite=" + _lastRawMultiplierSample.ToString("F2") + "\n");
        AiLog.AppendText("crashInk=" + _lastCrashInk + " orangeOk=" + _lastOrangeDigitsLikely + " crashOcr=" + _lastCrashOcrValue.ToString("F2") + "\n");
        AiLog.AppendText("resetVisual=" + _visualResetDetected + " resetAgeMs=" + (_visualResetTime == DateTime.MinValue ? -1 : (DateTime.Now - _visualResetTime).TotalMilliseconds).ToString("F0") + "\n");
        AiLog.AppendText("cfg: " + GetSettingsSummary() + "\n");
        AiLog.ScrollToEnd();
    });
}

private string GetSettingsSummary()
{
    return
        $"crashInkMin={_cfgCrashInkMin} crashDelta={_cfgCrashDelta:F3} crashStable={_cfgCrashStableFrames} crashStableStrong={_cfgCrashStableFramesStrong} crashCooldown={_cfgCrashCooldownSec:F1}s " +
        $"crashInkMax={_cfgCrashInkMax} crashRisingDelta={_cfgCrashRisingDelta:F2} multJumpFactor={_cfgMultMaxJumpFactor:F3} multJumpMin={_cfgMultMaxJumpMin:F2} multJumpMax={_cfgMultMaxJumpMax:F2} " +
        $"multMaxAdvancePerSec={_cfgMultMaxAdvancePerSec:F2} multUseTracker={(_cfgMultUseTracker ? 1 : 0)} multUseAiSmooth={(_cfgMultUseAiSmooth ? 1 : 0)}";
}

private bool ApplySetting(string name, double value, out string msg)
{
    msg = "OK";

    switch (name)
    {
        case "crashinkmin":
            _cfgCrashInkMin = (int)Math.Max(0, Math.Min(2000, value));
            break;
        case "crashinkmax":
            _cfgCrashInkMax = (int)Math.Max(50, Math.Min(20000, value));
            break;
        case "crashdelta":
            _cfgCrashDelta = Math.Max(0.001, Math.Min(1.0, value));
            break;
        case "crashstable":
            _cfgCrashStableFrames = (int)Math.Max(1, Math.Min(12, value));
            break;
        case "crashstablestrong":
            _cfgCrashStableFramesStrong = (int)Math.Max(1, Math.Min(12, value));
            break;
        case "crashcooldown":
            _cfgCrashCooldownSec = Math.Max(0.2, Math.Min(10.0, value));
            break;
        case "crashrisingdelta":
            _cfgCrashRisingDelta = Math.Max(0.01, Math.Min(2.0, value));
            break;
        case "multjumpfactor":
            _cfgMultMaxJumpFactor = Math.Max(0.001, Math.Min(1.0, value));
            break;
        case "multjumpmin":
            _cfgMultMaxJumpMin = Math.Max(0.01, Math.Min(50.0, value));
            break;
        case "multjumpmax":
            _cfgMultMaxJumpMax = Math.Max(0.05, Math.Min(200.0, value));
            break;
        case "multmaxadvancepersec":
            _cfgMultMaxAdvancePerSec = Math.Max(0.0, Math.Min(200.0, value));
            break;
        case "multusetracker":
            _cfgMultUseTracker = value >= 0.5;
            break;
        case "multuseaismooth":
            _cfgMultUseAiSmooth = value >= 0.5;
            break;
        default:
            msg = "Config desconhecida. Use /get para ver nomes.";
            return false;
    }

    SaveConfig();
    msg = "Config atualizada: " + GetSettingsSummary();
    return true;
}

public void ApplySettingFromUi(string name, double value)
{
    ApplySetting(name.ToLowerInvariant(), value, out _);
}

public void ApplySettingsBatch(SettingsValues v)
{
    _cfgCrashInkMin = (int)Math.Max(0, Math.Min(2000, v.CrashInkMin));
    _cfgCrashInkMax = (int)Math.Max(50, Math.Min(20000, v.CrashInkMax));
    _cfgCrashDelta = Math.Max(0.001, Math.Min(1.0, v.CrashDelta));
    _cfgCrashStableFrames = (int)Math.Max(1, Math.Min(12, v.CrashStableFrames));
    _cfgCrashStableFramesStrong = (int)Math.Max(1, Math.Min(12, v.CrashStableFramesStrong));
    _cfgCrashCooldownSec = Math.Max(0.2, Math.Min(10.0, v.CrashCooldownSec));
    _cfgCrashRisingDelta = Math.Max(0.01, Math.Min(2.0, v.CrashRisingDelta));

    _cfgMultMaxJumpFactor = Math.Max(0.001, Math.Min(1.0, v.MultMaxJumpFactor));
    _cfgMultMaxJumpMin = Math.Max(0.01, Math.Min(50.0, v.MultMaxJumpMin));
    _cfgMultMaxJumpMax = Math.Max(0.05, Math.Min(200.0, v.MultMaxJumpMax));
    _cfgMultMaxAdvancePerSec = Math.Max(0.0, Math.Min(200.0, v.MultMaxAdvancePerSec));
    _cfgMultUseTracker = v.MultUseTracker;
    _cfgMultUseAiSmooth = v.MultUseAiSmooth;

    SaveConfig();
}

public SettingsValues GetSettingsValues()
{
    return new SettingsValues
    {
        CrashInkMin = _cfgCrashInkMin,
        CrashInkMax = _cfgCrashInkMax,
        CrashDelta = _cfgCrashDelta,
        CrashStableFrames = _cfgCrashStableFrames,
        CrashStableFramesStrong = _cfgCrashStableFramesStrong,
        CrashCooldownSec = _cfgCrashCooldownSec,
        CrashRisingDelta = _cfgCrashRisingDelta,
        MultMaxJumpFactor = _cfgMultMaxJumpFactor,
        MultMaxJumpMin = _cfgMultMaxJumpMin,
        MultMaxJumpMax = _cfgMultMaxJumpMax,
        MultMaxAdvancePerSec = _cfgMultMaxAdvancePerSec,
        MultUseTracker = _cfgMultUseTracker,
        MultUseAiSmooth = _cfgMultUseAiSmooth
    };
}

public SettingsTuningSnapshot GetSettingsTuningSnapshot()
{
    return new SettingsTuningSnapshot
    {
        MultOcr = _lastMultOcrValue,
        MultProcessed = _currentMultiplier,
        WhiteInk = _lastWhiteInk,
        WhiteDigitsLikely = _lastWhiteDigitsLikely,
        CrashOcr = _lastCrashOcrValue,
        CrashInk = _lastCrashInk,
        OrangeDigitsLikely = _lastOrangeDigitsLikely,
        CrashStableCount = _crashStabilityCount,
        CrashStableValue = _lastStableCrash,
        RoundInProgress = _roundInProgress,
        VisualResetDetected = _visualResetDetected
    };
}

public void OpenSettings(object sender, RoutedEventArgs e)
{
    if (_settingsWindow == null || !_settingsWindow.IsVisible)
    {
        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Owner = this;
        _settingsWindow.Show();
        return;
    }
    _settingsWindow.Activate();
}

public void ResetCrashDefaults()
{
    _cfgCrashInkMin = 80;
    _cfgCrashInkMax = 1500;
    _cfgCrashDelta = 0.05;
    _cfgCrashStableFrames = 3;
    _cfgCrashStableFramesStrong = 2;
    _cfgCrashCooldownSec = 2.0;
    _cfgCrashRisingDelta = 0.10;
    SaveConfig();
}

public void ResetMultiplierDefaults()
{
    _cfgMultMaxJumpFactor = 0.08;
    _cfgMultMaxJumpMin = 0.30;
    _cfgMultMaxJumpMax = 3.0;
    _cfgMultMaxAdvancePerSec = 0;
    _cfgMultUseTracker = false;
    _cfgMultUseAiSmooth = true;
    SaveConfig();
}

private async Task RespondToChatAsync(string input)
{
    try
    {
        bool includeGame = input.Contains("game", StringComparison.OrdinalIgnoreCase) ||
                           input.Contains("tela", StringComparison.OrdinalIgnoreCase) ||
                           input.Contains("imagem", StringComparison.OrdinalIgnoreCase) ||
                           input.Contains("debug", StringComparison.OrdinalIgnoreCase);

        bool includeInternalLog = input.Contains("pensamento", StringComparison.OrdinalIgnoreCase) ||
                                  input.Contains("log", StringComparison.OrdinalIgnoreCase) ||
                                  input.Contains("probabilidade", StringComparison.OrdinalIgnoreCase) ||
                                  input.Contains("análise", StringComparison.OrdinalIgnoreCase) ||
                                  input.Contains("analise", StringComparison.OrdinalIgnoreCase);

        var snapshot = BuildSnapshot(includeGame, includeInternalLog);
        string reply = await _chatEngine.RespondAsync(input, snapshot, includeGame, default);

        Dispatcher.Invoke(() =>
        {
            AiChatHistory.AppendText($"IA: {reply}\n\n");
            AiChatHistory.ScrollToEnd();
        });
    }
    catch (Exception ex)
    {
        Dispatcher.Invoke(() =>
        {
            AiChatHistory.AppendText($"IA: erro ao responder: {ex.Message}\n\n");
            AiChatHistory.ScrollToEnd();
        });
    }
}

private ProgramStateSnapshot BuildSnapshot(bool includeGame, bool includeInternalLog)
{
    var timing = _crashTimingAI.Evaluate();
    var timingView = new CrashTimingView
    {
        WindowSize = _crashTimingAI.WindowSize,
        AvgSeconds = timing.AvgSeconds,
        StdSeconds = timing.StdSeconds,
        CurrentSeconds = timing.CurrentSeconds,
        Deviation = timing.Deviation,
        Confidence = timing.Confidence,
        Mode = timing.Mode.ToString(),
        Streak = timing.Streak,
        Action = timing.Action
    };

    var audioTail = _audioHistory.TakeLast(25).Reverse().Select(a => new AudioEventView
    {
        Type = a.Type.ToString(),
        FrequencyHz = a.Frequency,
        Amplitude = a.Amplitude,
        TimestampUtc = a.Timestamp.ToUniversalTime()
    }).ToList();

    string aiLogTail = "";
    if (includeInternalLog)
    {
        Dispatcher.Invoke(() =>
        {
            string t = AiLog.Text ?? "";
            aiLogTail = t.Length <= 2000 ? t : t.Substring(t.Length - 2000);
        });
    }

    string historyOcr = "";
    Dispatcher.Invoke(() => historyOcr = HistoryOcrDisplay.Text ?? "");

    string? gameB64 = includeGame ? _lastGamePngBase64 : null;
    int gw = includeGame ? _lastGameW : 0;
    int gh = includeGame ? _lastGameH : 0;

    return new ProgramStateSnapshot
    {
        TimestampUtc = DateTime.UtcNow,
        SettingsSummary = GetSettingsSummary(),
        CurrentMultiplier = _currentMultiplier,
        RoundInProgress = _roundInProgress,
        LastCrashDetected = _lastCrashDetected,
        CrashHistoryTail = _crashes.TakeLast(25).ToList(),
        MultiplierHistoryTail = _multiplierCrashes.TakeLast(25).ToList(),
        HistoryOcrText = historyOcr,
        AiLogTail = aiLogTail,
        GameFramePngBase64 = gameB64,
        GameFrameWidth = gw,
        GameFrameHeight = gh,
        AudioTail = audioTail,
        CrashTiming = timingView
    };
}

private void UpdateGameSnapshot(Mat matGame)
{
    if (matGame.Empty()) return;
    DateTime now = DateTime.UtcNow;
    if (_lastGameSnapshotTime != DateTime.MinValue && (now - _lastGameSnapshotTime).TotalMilliseconds < 900)
        return;

    try
    {
        int targetW = 320;
        int w = matGame.Width;
        int h = matGame.Height;
        if (w <= 0 || h <= 0) return;

        double scale = targetW / (double)w;
        int nh = Math.Max(1, (int)Math.Round(h * scale));
        using var resized = new Mat();
        Cv2.Resize(matGame, resized, new OpenCvSharp.Size(targetW, nh), 0, 0, InterpolationFlags.Area);
        Cv2.ImEncode(".png", resized, out var bytes);

        _lastGamePngBase64 = Convert.ToBase64String(bytes);
        _lastGameW = resized.Width;
        _lastGameH = resized.Height;
        _lastGameSnapshotTime = now;
    }
    catch
    {
    }
}

public void AiInput_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
{
    if (e.Key != Key.Enter)
        return;

    if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
        return;

    e.Handled = true;
    SendToAI(sender, new RoutedEventArgs());
}
private void SaveHistory()
{
    File.WriteAllText("history_full.json",
        JsonSerializer.Serialize(_crashes, new JsonSerializerOptions { WriteIndented = true }));
}

private void SaveTimedHistory()
{
    File.WriteAllText("history_timed.json",
        JsonSerializer.Serialize(_crashTimeHistory, new JsonSerializerOptions { WriteIndented = true }));
}

private void UpdateBankUI(double risk, CashoutDecision decision, double confidence)
{
    BankBalanceText.Text = $"R$ {_bankManager.Balance:F2}";

    double stake = _bankManager.GetRecommendedStake();
    BankStakeText.Text   = $"R$ {stake:F2}";

    double profit = _bankManager.SessionProfit;
    BankProfitText.Text      = $"{(profit >= 0 ? "+" : "")}R$ {profit:F2}";
    BankProfitText.Foreground = profit >= 0 ? MediaBrushes.Lime : MediaBrushes.Red;

    RiskProgressBar.Value = risk;
    RiskValueText.Text    = $"{risk:F0}%";

    if (risk >= 75)
    {
        RiskProgressBar.Foreground = MediaBrushes.Red;
        RiskValueText.Foreground   = MediaBrushes.Red;
    }
    else if (risk >= 50)
    {
        RiskProgressBar.Foreground = MediaBrushes.Orange;
        RiskValueText.Foreground   = MediaBrushes.Orange;
    }
    else
    {
        RiskProgressBar.Foreground = MediaBrushes.Lime;
        RiskValueText.Foreground   = MediaBrushes.Lime;
    }

    string status = _bankManager.GetProtectionStatus();
    BankProtectionStatus.Text = status;
    BankProtectionStatus.Foreground = status switch
    {
        "PARAR SESSAO" => MediaBrushes.Red,
        "RISCO ALTO"   => MediaBrushes.OrangeRed,
        "CAUTELA"      => MediaBrushes.Orange,
        "MOMENTO BOM"  => MediaBrushes.Cyan,
        _              => MediaBrushes.Lime
    };

    ConfidenceText.Text = $"{confidence:F0}%";
    ConfidenceText.Foreground = confidence >= 55
        ? MediaBrushes.Cyan
        : confidence >= 38 ? MediaBrushes.Orange : MediaBrushes.Gray;

    switch (decision)
    {
        case CashoutDecision.CashoutNow:
            CashoutDecisionText.Text       = $"SAIR AGORA! Risco {risk:F0}% [{_riskEngine.RiskReason}]";
            CashoutDecisionText.Foreground = MediaBrushes.Red;
            break;
        case CashoutDecision.CashoutSoon:
            CashoutDecisionText.Text       = $"ATENCAO: risco subindo ({risk:F0}%)";
            CashoutDecisionText.Foreground = MediaBrushes.Orange;
            break;
        case CashoutDecision.Hold:
            if (_roundInProgress)
            {
                CashoutDecisionText.Text       = $"Seguro - manter ({risk:F0}%)";
                CashoutDecisionText.Foreground = MediaBrushes.Lime;
            }
            else
            {
                var piDec = _selfAI.PatternAI.Evaluate(_crashes, _selfAI.GetProbAbove(2.0), _selfAI.Accuracy);
                bool enterPI   = piDec.ShouldEnter;
                bool enterConf = _cashoutCtrl.ShouldEnter(confidence);
                bool enter     = enterPI && enterConf;

                string regime = piDec.RecentShift ? " [REGIME MUDOU]" : "";
                string probs  = $" <2x:{piDec.ChanceLow:F0}% 2-5x:{piDec.ChanceMid:F0}% >5x:{piDec.ChanceHigh:F0}%";
                CashoutDecisionText.Text       = enter
                    ? $"ENTRAR{regime}{probs}"
                    : $"NAO ENTRAR{regime}{probs}";
                CashoutDecisionText.Foreground = enter
                    ? (piDec.RecentShift ? MediaBrushes.Orange : MediaBrushes.Lime)
                    : MediaBrushes.Gray;
            }
            break;
    }
}

private double ComputeCrashConfidence(OpenCvSharp.Mat crashMask, double value, int stabilityCount, double lastStable)
{
    try
    {
        if (crashMask == null || crashMask.Empty())
            return 0.0;

        int ink = OpenCvSharp.Cv2.CountNonZero(crashMask);

        OpenCvSharp.Cv2.FindContours(crashMask, out OpenCvSharp.Point[][] contours, out _, OpenCvSharp.RetrievalModes.External, OpenCvSharp.ContourApproximationModes.ApproxSimple);
        if (contours == null || contours.Length == 0)
            return 0.0;

        var rect = contours.Select(c => OpenCvSharp.Cv2.BoundingRect(c))
                           .OrderByDescending(r => r.Width * r.Height)
                           .FirstOrDefault();

        double area = rect.Width * rect.Height;
        double coverage = area / Math.Max(1.0, crashMask.Width * crashMask.Height);

        double inkScore = Math.Min(1.0, ink / 800.0);
        double covScore = Math.Min(1.0, coverage * 3.0);

        double stabScore = Math.Min(1.0, stabilityCount / 3.0);

        double proxScore = 0.5;
        if (lastStable > 0)
        {
            double diff = Math.Abs(value - lastStable);
            proxScore = diff <= 0.05 ? 1.0 : diff <= 0.10 ? 0.8 : diff <= 0.20 ? 0.6 : 0.4;
        }

        double conf = (inkScore * 0.30) + (covScore * 0.25) + (stabScore * 0.25) + (proxScore * 0.20);
        conf = Math.Max(0.0, Math.Min(1.0, conf));
        return conf;
    }
    catch
    {
        return 0.0;
    }
}
private bool IsValidMultiplier(double value)
{
    if (value < 1 || value > 100) return false;

    // ignora valores absurdos comuns do OCR bugado
    if (value == 11 || value == 111 || value == 0) return false;

    return true;
}
private bool LooksLikeRealNumber(double value)
{
    string s = value.ToString("F2");

    // número válido sempre tem 2 casas decimais reais
    if (!s.Contains(".")) return false;

    // evita coisas tipo 1.00 constante travado
    if (value == 1.00) return false;

    return true;
}

//AUDIO AI
private void OnAudioEvent(string sound)
{
    _lastAudioEvent = sound;

    // 🧠 IA APRENDE COM O ÁUDIO
    _selfAI.AddAudioEvent(sound);

    Dispatcher.Invoke(() =>
    {
        AiLog.AppendText($"\nÁudio: {sound}");
        AiLog.ScrollToEnd();
    });
}
private void OnAudioDataEvent(CrashQuantLab.Audio.AudioEventData data)
{
    UpdateAudioNoiseFloor(data.Amplitude);
    if (UpdateAudioMuteState(data.Amplitude))
    {
        Dispatcher.Invoke(() =>
        {
            AudioRoundCaptureText.Text = $"Rodada: {(_roundInProgress ? "ATIVA" : "PARADA")}\nÁudio mudo";
        });
        return;
    }

    var typed = new CrashQuantLab.Audio.AudioEventData
    {
        Type = ClassifyAudioByFrequency(data.Frequency, data.Amplitude),
        Frequency = data.Frequency,
        Amplitude = data.Amplitude,
        Timestamp = data.Timestamp
    };

    _audioHistory.Add(typed);
    if (_audioHistory.Count > 200)
        _audioHistory.RemoveAt(0);
    Dispatcher.Invoke(() =>
    {
        string label = FormatAudioLabel(typed.Type);
        AudioHistoryList.Items.Insert(0, $"{label} | {typed.Frequency:F0}Hz | {typed.Amplitude:F2}");
        if (AudioHistoryList.Items.Count > 200)
            AudioHistoryList.Items.RemoveAt(AudioHistoryList.Items.Count - 1);

        AudioRoundCaptureText.Text = $"Rodada: {(_roundInProgress ? "ATIVA" : "PARADA")}\n" +
                                     $"Evento: {label}\n" +
                                     $"Freq: {typed.Frequency:F0} Hz\n" +
                                     $"Amp: {typed.Amplitude:F2}";
        AudioFreqReaderList.Items.Insert(0, $"{DateTime.Now:HH:mm:ss} | {label} | {typed.Frequency:F0} Hz | {typed.Amplitude:F2}");
        if (AudioFreqReaderList.Items.Count > 200)
            AudioFreqReaderList.Items.RemoveAt(AudioFreqReaderList.Items.Count - 1);
        UpdateAudioCanvas(typed.Frequency, typed.Amplitude);
    });
    _selfAI.AddAudioPattern(typed);
    AnalyzeAudioPatterns();
}

private void UpdateAudioNoiseFloor(double amp)
{
    if (amp <= 0) return;

    if (_audioNoiseSamples < 50)
    {
        _audioNoiseFloor = (_audioNoiseFloor * _audioNoiseSamples + amp) / (_audioNoiseSamples + 1);
        _audioNoiseSamples++;
        return;
    }

    // Atualiza lentamente para acompanhar ruído ambiente sem seguir picos
    if (amp < _audioNoiseFloor * 2.0)
        _audioNoiseFloor = (_audioNoiseFloor * 0.97) + (amp * 0.03);
}

private bool UpdateAudioMuteState(double amp)
{
    DateTime now = DateTime.UtcNow;

    // EMA para suavização multi-frame (não decisão instantânea)
    if (_audioAvgAmp <= 0) _audioAvgAmp = amp;
    _audioAvgAmp = (_audioAvgAmp * 0.85) + (amp * 0.15);

    // Thresholds (mais robustos contra falsos positivos)
    double absoluteMin = 0.002;
    double dynamicMin = (_audioNoiseSamples < 10)
        ? absoluteMin
        : Math.Max(absoluteMin, _audioNoiseFloor * 0.90); // menos agressivo

    bool below = _audioAvgAmp < dynamicMin;

    if (below)
    {
        if (_audioBelowSince == DateTime.MinValue)
            _audioBelowSince = now;

        // Requer silêncio contínuo por pelo menos 600ms
        if ((now - _audioBelowSince).TotalMilliseconds >= 600)
            _audioMuted = true;
    }
    else
    {
        // Ignora picos curtos de silêncio: só desliga se ficar acima por 300ms
        if (_audioMuted)
        {
            // Histerese: exige margem acima do dynamicMin para sair do mudo
            if (_audioAvgAmp > dynamicMin * 1.20)
                _audioMuted = false;
        }
        _audioBelowSince = DateTime.MinValue;
    }

    return _audioMuted;
}
private void ClearAudioHistory(object s, RoutedEventArgs e)
{
    _audioHistory.Clear();
    _audioNoiseFloor = 0;
    _audioNoiseSamples = 0;
    _audioAvgAmp = 0;
    _audioBelowSince = DateTime.MinValue;
    _audioMuted = false;
    Dispatcher.Invoke(() =>
    {
        AudioHistoryList.Items.Clear();
        AudioStatsText.Text = "Aguardando análise...";
        AudioRoundCaptureText.Text = "Aguardando áudio...";
    });
}
private void ClearMultiplierHistory(object s, RoutedEventArgs e)
{
    _multiplierCrashes.Clear();
    Dispatcher.Invoke(() => MultiplierHistoryList.Items.Clear());
}
private double NormalizeMultiplier(double value)
{
    if (double.IsNaN(value) || double.IsInfinity(value))
        return 1.00;

    value = Math.Max(1.00, value);
    value = Math.Min(100.00, value);

    if (value < 1.00) value = 1.00;

    return Math.Round(value, 2);
}
private double SmoothMultiplier(double raw)
{
    double predicted = _ai.PredictNextMultiplier(_chart);
    return (raw * 0.6) + (predicted * 0.4);
}
private double SmoothWithAI(double raw)
{
    double aiPrediction = _selfAI.GetExpectedMultiplier(_chart);
    double blended = (raw * 0.7) + (aiPrediction * 0.3);
    if (blended > raw) blended = raw;
    return blended;
}
private bool IsReliable(double value)
{
    if (value < 1.01 || value > 100.0) return false;
    // Permite pequenas variações; só considera "travado" se diferença for praticamente zero
    if (Math.Abs(value - _currentMultiplier) < 0.00001) return false;
    return true;
}
private void RefineLastMultiplierCrash(double officialCrash)
{
    Dispatcher.Invoke(() =>
    {
        MultiplierHistoryList.Items.Insert(0, $"{officialCrash:F2}x");
        if (MultiplierHistoryList.Items.Count > 200)
            MultiplierHistoryList.Items.RemoveAt(MultiplierHistoryList.Items.Count - 1);
    });
}
private CrashQuantLab.Audio.AudioEventType ClassifyAudioByFrequency(double freq, double amp)
{
    if (_lastRoundStartTime != DateTime.MinValue && (DateTime.Now - _lastRoundStartTime).TotalSeconds < 2)
        return CrashQuantLab.Audio.AudioEventType.GameStart;

    if (!_roundInProgress && freq > 0 && amp > 0.01 && freq < 1200)
        return CrashQuantLab.Audio.AudioEventType.BettingPhase;

    double avgFreq = _audioHistory.Count > 0 ? _audioHistory.Average(x => x.Frequency) : freq;
    if (_audioHistory.Count > 10 && Math.Abs(freq - avgFreq) > 500 && amp > 0.01)
        return CrashQuantLab.Audio.AudioEventType.PatternChange;

    if (amp > 0.05 && freq > 1200)
        return CrashQuantLab.Audio.AudioEventType.Crash;

    if (_roundInProgress && freq > 1200)
        return CrashQuantLab.Audio.AudioEventType.MultiplierRunning;

    return CrashQuantLab.Audio.AudioEventType.PatternChange;
}
private static string FormatAudioLabel(CrashQuantLab.Audio.AudioEventType type)
{
    switch (type)
    {
        case CrashQuantLab.Audio.AudioEventType.BettingPhase: return "Fase de Apostas";
        case CrashQuantLab.Audio.AudioEventType.GameStart: return "Preparar...";
        case CrashQuantLab.Audio.AudioEventType.MultiplierRunning: return "Multiplicador";
        case CrashQuantLab.Audio.AudioEventType.Crash: return "Crash";
        case CrashQuantLab.Audio.AudioEventType.PatternChange: return "Mudança de Padrão";
        default: return type.ToString();
    }
}
private void AnalyzeAudioPatterns()
{
    if (_audioHistory.Count == 0) return;

    int crashCount = _audioHistory.Count(x => x.Type == CrashQuantLab.Audio.AudioEventType.Crash);
    double avgFreq = _audioHistory.Average(x => x.Frequency);
    int patternShiftRate = _audioHistory.Count(x => x.Type == CrashQuantLab.Audio.AudioEventType.PatternChange);

    string intervalText = "";
    var crashes = _audioHistory.Where(a => a.Type == CrashQuantLab.Audio.AudioEventType.Crash).OrderBy(a => a.Timestamp).ToList();
    if (crashes.Count >= 2)
    {
        double avg = crashes.Zip(crashes.Skip(1), (a, b) => (b.Timestamp - a.Timestamp).TotalSeconds).Average();
        intervalText = $"\nIntervalo médio entre crashes: {avg:F1}s";
    }

    string summary =
        "AUDIO STATS:\n" +
        $"Crashes detectados: {crashCount}\n" +
        $"Frequência média: {avgFreq:F0}Hz\n" +
        $"Mudanças de padrão: {patternShiftRate}" +
        intervalText;

    Dispatcher.Invoke(() =>
    {
        AudioStatsText.Text = summary;
    });

    _selfAI.LearnFromAudioStats(crashCount, avgFreq, patternShiftRate);
}
private void UpdateAudioCanvas(double freq, double amp)
{
    Dispatcher.Invoke(() =>
    {
        AudioCanvas.Children.Clear();
        double w = AudioCanvas.ActualWidth > 0 ? AudioCanvas.ActualWidth : 640;
        double h = AudioCanvas.ActualHeight > 0 ? AudioCanvas.ActualHeight : 160;
        int bars = 16;
        double barWidth = w / bars * 0.8;
        Random rng = new Random((int)DateTime.Now.Ticks);
        for (int i = 0; i < bars; i++)
        {
            double scale = amp * 8.0;
            double fmod = (freq % 1600) / 1600.0;
            double height = Math.Max(4, h * Math.Min(1.0, scale * (0.4 + 0.6 * Math.Abs(Math.Sin(fmod * Math.PI * (i + 1))))));
            var rect = new System.Windows.Shapes.Rectangle
            {
                Width = barWidth,
                Height = height,
                Fill = System.Windows.Media.Brushes.Cyan
            };
            double x = i * (w / bars) + (w / bars - barWidth) / 2.0;
            double y = h - height;
            System.Windows.Controls.Canvas.SetLeft(rect, x);
            System.Windows.Controls.Canvas.SetTop(rect, y);
            AudioCanvas.Children.Add(rect);
        }
    });
}
private bool _dragging;
private System.Windows.Point _start;
private UIElement? _dragElement;
private void OnBlockMouseDown(object sender, MouseButtonEventArgs e)
{
    _dragging = true;
    _dragElement = (UIElement)sender;
    _start = e.GetPosition(this);
    _dragElement.CaptureMouse();
}
private void OnBlockMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
{
    if (!_dragging || _dragElement == null) return;
    var pos = e.GetPosition(this);
    double dx = pos.X - _start.X;
    double dy = pos.Y - _start.Y;
    var transform = _dragElement.RenderTransform as System.Windows.Media.TranslateTransform;
    if (transform == null)
    {
        transform = new System.Windows.Media.TranslateTransform();
        _dragElement.RenderTransform = transform;
    }
    transform.X += dx;
    transform.Y += dy;
    _start = pos;
}
private void OnBlockMouseUp(object sender, MouseButtonEventArgs e)
{
    _dragging = false;
    _dragElement?.ReleaseMouseCapture();
    _dragElement = null;
}
}
