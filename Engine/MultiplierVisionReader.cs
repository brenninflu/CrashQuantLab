using OpenCvSharp;

namespace CrashQuantLab.Engine;

public class MultiplierVisionReader
{
    public double Read(Mat img)
    {
        if (img.Empty())
            return 0;

        // 🔥 SEM OCR por enquanto
        return 0;
    }
}