using OpenCvSharp;

namespace CrashQuantLab.CV;

public class OrangeCrashDetector
{
    public bool Detect(Mat mat)
    {
        Mat hsv = new();
        Cv2.CvtColor(mat, hsv, ColorConversionCodes.BGR2HSV);

        Scalar lower = new(5, 150, 150);
        Scalar upper = new(20, 255, 255);

        Mat mask = new();
        Cv2.InRange(hsv, lower, upper, mask);

        int orangePixels = Cv2.CountNonZero(mask);

        return orangePixels > 500;
    }
}