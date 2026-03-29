using OpenCvSharp;
using System.IO;

namespace CrashQuantLab.NULL;

public class DigitTrainer
{
    private string dataset = "digit_dataset";

    public DigitTrainer()
    {
        Directory.CreateDirectory(dataset);
    }

    public void SaveDigit(Mat img, string label)
    {
        string path = $"{dataset}/{label}_{System.Guid.NewGuid()}.png";
        Cv2.ImWrite(path, img);
    }
}