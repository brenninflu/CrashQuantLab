using System;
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

using MediaBrushes = System.Windows.Media.Brushes;
using WpfPoint = System.Windows.Point;
using DrawingRectangle = System.Drawing.Rectangle;

using CrashQuantLab.Services;
using CrashQuantLab.AI;
using CrashQuantLab.ML;
using CrashQuantLab.Audio;
using CrashQuantLab.Engine;
using CrashQuantLab.Vision;

using OpenCvSharp;
public class AppConfig
{
    public int MultX { get; set; }
    public int MultY { get; set; }
    public int MultW { get; set; }
    public int MultH { get; set; }

    public int CrashX { get; set; }
    public int CrashY { get; set; }
    public int CrashW { get; set; }
    public int CrashH { get; set; }

    public int GameX { get; set; }
    public int GameY { get; set; }
    public int GameW { get; set; }
    public int GameH { get; set; }

    public int HistX { get; set; }
    public int HistY { get; set; }
    public int HistW { get; set; }
    public int HistH { get; set; }

    public string? LlmBaseUrl { get; set; }
    public string? LlmApiKey { get; set; }
    public string? LlmModel { get; set; }

    public int? CrashInkMin { get; set; }
    public double? CrashDelta { get; set; }
    public int? CrashStableFrames { get; set; }
    public int? CrashStableFramesStrong { get; set; }
    public double? CrashCooldownSec { get; set; }
    public int? CrashInkMax { get; set; }
    public double? MultMaxJumpFactor { get; set; }
    public double? MultMaxJumpMin { get; set; }
    public double? MultMaxJumpMax { get; set; }
    public double? CrashRisingDelta { get; set; }

    public bool? MultUseTracker { get; set; }
    public bool? MultUseAiSmooth { get; set; }
    public double? MultMaxAdvancePerSec { get; set; }
}
