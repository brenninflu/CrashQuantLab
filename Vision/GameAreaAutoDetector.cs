using System.Drawing;

namespace CrashQuantLab.Vision;

public class GameAreaAutoDetector
{
    public Rectangle? FindGame(Bitmap screen)
    {
        int step = 150;

        for (int y = 0; y < screen.Height - 200; y += step)
        {
            for (int x = 0; x < screen.Width - 200; x += step)
            {
                Color p = screen.GetPixel(x, y);

                if (IsGameBlue(p))
                {
                    return new Rectangle(
                        x - 1000,
                        y - 500,
                        1600,
                        900
                    );
                }
            }
        }

        return null;
    }

    private bool IsGameBlue(Color p)
    {
        return p.B > 100 && p.R < 120 && p.G < 120;
    }
}