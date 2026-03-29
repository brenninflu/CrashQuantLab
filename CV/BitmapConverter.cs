using OpenCvSharp;
using OpenCvSharp.Extensions;
using System.Drawing;

namespace CrashQuantLab.CV;

public static class BitmapConverter
{
    public static Mat ToMat(Bitmap bmp)
    {
        if (bmp == null)
            return new Mat();

        return OpenCvSharp.Extensions.BitmapConverter.ToMat(bmp);
    }
}