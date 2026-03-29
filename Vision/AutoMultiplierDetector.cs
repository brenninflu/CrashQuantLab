using OpenCvSharp;
using OpenCvSharp.Extensions;
using Tesseract;
using System.Drawing;
using System.Text.RegularExpressions;

namespace CrashQuantLab.Vision;

public class AutoMultiplierDetector
{
    private readonly TesseractEngine _engine;

    private double _lastValid = 1.0;
    private DateTime _lastReadTime = DateTime.MinValue;

    private const int OCR_INTERVAL_MS = 50; // Mais rápido para tempo real

    public AutoMultiplierDetector()
    {
        _engine = new TesseractEngine("./tessdata", "eng", EngineMode.Default);

        // 🔥 OTIMIZADO: SingleWord é melhor para números isolados
        _engine.DefaultPageSegMode = PageSegMode.SingleWord;
        _engine.SetVariable("tessedit_char_whitelist", "0123456789.xX,");
    }

    // =============================
    // OCR RAW (texto puro)
    // =============================
    public string ReadRaw(Mat frame)
    {
        try
        {
            if (frame.Empty())
                return "";

            using var gray = new Mat();
            if (frame.Channels() == 3)
                Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
            else
                frame.CopyTo(gray);

            using var thresh = new Mat();
            Cv2.Threshold(gray, thresh, 180, 255, ThresholdTypes.Binary);

            using Bitmap bmp = BitmapConverter.ToBitmap(thresh);
            using Pix pix = PixConverter.ToPix(bmp);
            using Page page = _engine.Process(pix);

            string text = page.GetText()?.Trim() ?? "";
            
            return text;
        }
        catch
        {
            return "";
        }
    }

    // =============================
    // ALIAS (compatibilidade)
    // =============================
    public string DetectRaw(Mat img)
    {
        return ReadRaw(img); 
    }

    // =============================
    // DETECT MULTI (Para a barra de histórico - V2 com suporte a máscara)
    // =============================
    public List<double> DetectMulti(Mat frame)
    {
        var results = new List<double>();
        try
        {
            if (frame.Empty()) return results;

            using var gray = new Mat();
            if (frame.Channels() == 3)
            {
                // 🔥 NOVO: Filtro de brancos para ignorar fundos coloridos (cinza, amarelo, vermelho)
                var hsv = new Mat();
                Cv2.CvtColor(frame, hsv, ColorConversionCodes.BGR2HSV);
                Scalar lowerWhite = new Scalar(0, 0, 180); // V alto para capturar branco/claro
                Scalar upperWhite = new Scalar(180, 60, 255); // S baixo para ignorar cores fortes
                Cv2.InRange(hsv, lowerWhite, upperWhite, gray);
            }
            else
                frame.CopyTo(gray);

            // Binarização e limpeza agressiva
            using var thresh = new Mat();
            Cv2.Threshold(gray, thresh, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
            
            // 🔥 MELHORIA: Dilatação leve para conectar caracteres do mesmo número (ex: ponto decimal)
            var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(3, 2));
            Cv2.MorphologyEx(thresh, thresh, MorphTypes.Close, kernel);

            // Encontrar contornos para separar cada número
            Cv2.FindContours(thresh, out var contours, out _, RetrievalModes.External, ContourApproximationModes.ApproxSimple);

            var rects = contours
                .Select(c => Cv2.BoundingRect(c))
                .Where(r => r.Width > 15 && r.Height > 15) // Filtro mais rigoroso para evitar ruído
                .OrderBy(r => r.X) 
                .ToList();

            // 🔥 MELHORIA: Agrupar retângulos que estão muito próximos (mesmo número)
            var groupedRects = new List<OpenCvSharp.Rect>();
            if (rects.Count > 0)
            {
                var current = rects[0];
                for (int i = 1; i < rects.Count; i++)
                {
                    if (rects[i].X - (current.X + current.Width) < 15) // Se a distância for pequena
                    {
                        current = OpenCvSharp.Rect.Union(current, rects[i]);
                    }
                    else
                    {
                        groupedRects.Add(current);
                        current = rects[i];
                    }
                }
                groupedRects.Add(current);
            }

            foreach (var rect in groupedRects)
            {
                using var roi = new Mat(gray, rect);
                // Margem de segurança
                Cv2.CopyMakeBorder(roi, roi, 5, 5, 5, 5, BorderTypes.Constant, Scalar.Black);
                
                Cv2.Resize(roi, roi, new OpenCvSharp.Size(), 3, 3, InterpolationFlags.Cubic);
                Cv2.Threshold(roi, roi, 127, 255, ThresholdTypes.Binary);

                using Bitmap bmp = BitmapConverter.ToBitmap(roi);
                using Pix pix = PixConverter.ToPix(bmp);
                using Page page = _engine.Process(pix);

                string text = page.GetText()?.Trim() ?? "";
                text = text.Replace(",", ".").Replace(" ", "").Replace("x", "").Replace("X", "");
                
                var match = Regex.Match(text, @"\d+(\.\d+)?");
                if (match.Success && double.TryParse(match.Value, 
                    System.Globalization.NumberStyles.Any, 
                    System.Globalization.CultureInfo.InvariantCulture, 
                    out double val))
                {
                    if (val >= 1.0 && val <= 100.0)
                        results.Add(val);
                }
            }
        }
        catch { }
        return results;
    }

    // =============================
    // DETECT FROM MASK (Geral para Crash e Multiplier)
    // =============================
    public double DetectFromMask(Mat mask)
    {
        try
        {
            // 🔥 Reduzi o threshold de pixels para capturar números menores ou mais finos
            if (mask.Empty() || Cv2.CountNonZero(mask) < 50)
                return 0;

            using var roi = new Mat();
            mask.CopyTo(roi);

            // 🔧 OCR estável (evita duplicar dígitos como '33' vindos de banners)
            Cv2.Resize(roi, roi, new OpenCvSharp.Size(), 2, 2, InterpolationFlags.Area);
            var kernel = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(1, 1));
            Cv2.MorphologyEx(roi, roi, MorphTypes.Open, kernel);

            Cv2.GaussianBlur(roi, roi, new OpenCvSharp.Size(3, 3), 0);
            Cv2.Threshold(roi, roi, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            using Bitmap bmp = BitmapConverter.ToBitmap(roi);
            using Pix pix = PixConverter.ToPix(bmp);
            using Page page = _engine.Process(pix);

            string text = page.GetText()?.Trim() ?? "";
            
            text = text.Replace(",", ".").Replace(" ", "").Replace("x", "").Replace("X", "");
            // Evita leitura duplicada de dígitos (e.g., '33.00') quando só há um '3' visível
            var match = Regex.Match(text, @"\b\d{1,2}(\.\d{1,2})?\b");

            if (match.Success && double.TryParse(match.Value, 
                System.Globalization.NumberStyles.Any, 
                System.Globalization.CultureInfo.InvariantCulture, 
                out double result))
            {
                if (result >= 1.0 && result <= 100.0)
                    return result;
            }

            return 0;
        }
        catch { return 0; }
    }

    // =============================
    // DETECT CRASH (Alias para compatibilidade)
    // =============================
    public double DetectCrash(Mat mask)
    {
        return DetectFromMask(mask);
    }

    // =============================
    // DETECT (double)
    // =============================
    public double Detect(Mat frame)
    {
        try
        {
            if (frame.Empty())
                return _lastValid;

            // ===== COOLDOWN =====
            if ((DateTime.Now - _lastReadTime).TotalMilliseconds < OCR_INTERVAL_MS)
                return _lastValid;

            _lastReadTime = DateTime.Now;

            using var gray = new Mat();
            if (frame.Channels() == 3)
                Cv2.CvtColor(frame, gray, ColorConversionCodes.BGR2GRAY);
            else
                frame.CopyTo(gray);

            using var thresh = new Mat();
            Cv2.Threshold(gray, thresh, 190, 255, ThresholdTypes.Binary); // Thresh mais alto para números brancos

            Cv2.FindContours(
                thresh,
                out OpenCvSharp.Point[][] contours,
                out _,
                RetrievalModes.External,
                ContourApproximationModes.ApproxSimple);

            // ===== MAIOR REGIÃO (número)
            var bestRect = contours
                .Select(c => Cv2.BoundingRect(c))
                .Where(r => r.Width > 30 && r.Height > 15) // Menor limite para capturar números pequenos no início
                .OrderByDescending(r => r.Width * r.Height)
                .FirstOrDefault();

            if (bestRect.Width == 0)
                return _lastValid;

            using var roi = new Mat(gray, bestRect);

            // ===== MELHORIA OCR (V8) =====
            // Redimensiona com alta qualidade
            Cv2.Resize(roi, roi, new OpenCvSharp.Size(), 3, 3, InterpolationFlags.Cubic);
            
            // Dilatação para reforçar dígitos (melhora leitura de 3, 8, 9)
            var kernelDilate = Cv2.GetStructuringElement(MorphShapes.Rect, new OpenCvSharp.Size(2, 2));
            Cv2.MorphologyEx(roi, roi, MorphTypes.Dilate, kernelDilate);

            // Aumenta o contraste e nitidez
            Cv2.GaussianBlur(roi, roi, new OpenCvSharp.Size(3, 3), 0);
            Cv2.AddWeighted(roi, 1.5, roi, -0.5, 0, roi); // Unsharp mask
            
            // Threshold dinâmico (Otsu) para melhor separação de fundo
            Cv2.Threshold(roi, roi, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);

            using Bitmap bmp = BitmapConverter.ToBitmap(roi);
            using Pix pix = PixConverter.ToPix(bmp);
            using Page page = _engine.Process(pix);

            string text = page.GetText()?.Trim() ?? "";

            // 🔥 FILTRO: Se tiver o nome "betano" ou muitas letras, ignora
            if (text.ToLower().Contains("betano") || Regex.IsMatch(text, @"[a-zA-Z]{4,}"))
                return _lastValid;

            // ===== LIMPEZA
            text = text.Replace(",", ".").Replace(" ", "").Replace("x", "").Replace("X", "");

            var match = Regex.Match(text, @"\d+(\.\d+)?"); 

            if (match.Success)
            {
                if (double.TryParse(match.Value,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out double result))
                {
                    if (result >= 1.0 && result <= 100.0)
                    {
                        _lastValid = result;
                        return result;
                    }
                }
            }

            return _lastValid;
        }
        catch
        {
            return _lastValid;
        }
    }
}
