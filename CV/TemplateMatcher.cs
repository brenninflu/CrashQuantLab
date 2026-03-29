using OpenCvSharp;
using System.Collections.Generic;
using System.IO;

namespace CrashQuantLab.CV;

public class TemplateMatcher
{
    private Dictionary<string, Mat> templates = new();

    public TemplateMatcher()
    {
        LoadTemplates();
    }

    private void LoadTemplates()
    {
        var files = Directory.GetFiles("CV/Templates");

        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);

            templates[name] = Cv2.ImRead(file, ImreadModes.Grayscale);
        }
    }

    public string Read(Mat image)
    {
        Cv2.CvtColor(image, image, ColorConversionCodes.BGR2GRAY);

        string result = "";

        foreach (var t in templates)
        {
            var res = image.MatchTemplate(t.Value, TemplateMatchModes.CCoeffNormed);

            Cv2.MinMaxLoc(res, out _, out double max, out _, out _);

            if (max > 0.88)
                result += t.Key;
        }

        return result;
    }
}