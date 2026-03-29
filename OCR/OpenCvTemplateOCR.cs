using OpenCvSharp;
using System.Collections.Generic;
using System.IO;

namespace CrashQuantLab.OCR;

public class OpenCvTemplateOCR
{
    private Dictionary<string, Mat> _templates = new();

    public OpenCvTemplateOCR()
    {
        LoadTemplates();
    }

    private void LoadTemplates()
    {
        string dir = "OCR/Templates";

        foreach (var file in Directory.GetFiles(dir))
        {
            string key = Path.GetFileNameWithoutExtension(file);
            _templates[key] = Cv2.ImRead(file, ImreadModes.Grayscale);
        }
    }

    public string ReadMultiplier(Mat img)
    {
        Cv2.CvtColor(img, img, ColorConversionCodes.BGR2GRAY);

        string result = "";

        foreach (var t in _templates)
        {
            var res = img.MatchTemplate(t.Value, TemplateMatchModes.CCoeffNormed);

            Cv2.MinMaxLoc(res, out _, out double max, out _, out _);

            if (max > 0.85)
            {
                result += t.Key;
            }
        }

        return result;
    }
}