using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace CrashQuantLab.Services;

public class ScreenCaptureService
{
    public Bitmap CaptureRegion(Rectangle region)
    {
        Bitmap bmp = new Bitmap(region.Width, region.Height, PixelFormat.Format24bppRgb);

        using Graphics g = Graphics.FromImage(bmp);

        g.CopyFromScreen(
            region.X,
            region.Y,
            0,
            0,
            region.Size,
            CopyPixelOperation.SourceCopy);

        return bmp;
    }

    public Bitmap CaptureFullScreen()
    {
        var bounds = Screen.PrimaryScreen?.Bounds ?? new Rectangle(0, 0, 1920, 1080);

        Bitmap bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);

        using Graphics g = Graphics.FromImage(bmp);

        g.CopyFromScreen(
            bounds.X,
            bounds.Y,
            0,
            0,
            bounds.Size,
            CopyPixelOperation.SourceCopy);

        return bmp;
    }
}