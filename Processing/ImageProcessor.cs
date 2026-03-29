using System.Drawing;

namespace CrashQuantLab;

public static class ImageProcessor
{
    public static Bitmap Preprocess(Bitmap original)
    {
        Bitmap bmp = new Bitmap(original.Width, original.Height);

        for (int y = 0; y < original.Height; y++)
        {
            for (int x = 0; x < original.Width; x++)
            {
                var p = original.GetPixel(x, y);

                int gray = (p.R + p.G + p.B) / 3;

                if (gray > 170)
                    bmp.SetPixel(x, y, Color.White);
                else
                    bmp.SetPixel(x, y, Color.Black);
            }
        }

        return bmp;
    }
}