using OpenCvSharp;
using System.Collections.Generic;
using System.Globalization;

namespace CrashQuantLab.Engine;

public class HistoryVisionReader
{
    public List<double> ReadHistory(Mat img)
    {
        List<double> values = new();

        if (img.Empty())
            return values;

        int columns = 12;
        int cellWidth = img.Width / columns;

        for (int i = 0; i < columns; i++)
        {
            var roi = new Rect(i * cellWidth, 0, cellWidth, img.Height);
            var cell = new Mat(img, roi);

            double v = Extract(cell);

            if (v > 0)
                values.Add(v);
        }

        values.Reverse();
        return values;
    }

    // 🔥 SEM OCR (placeholder por enquanto)
    private double Extract(Mat img)
    {
        // aqui você pode depois colocar visão real
        return 0;
    }
}