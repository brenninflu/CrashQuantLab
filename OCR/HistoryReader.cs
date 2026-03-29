using System.Text.RegularExpressions;
using System.Globalization;

namespace CrashQuantLab.OCR;

public class HistoryReader
{
    public List<double> Read(string text)
    {
        List<double> list = new();

        var matches = Regex.Matches(text, @"\d+[,\.]\d+");

        foreach (Match m in matches)
        {
            string v = m.Value.Replace(",", ".");

            if (double.TryParse(
                v,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double value))
            {
                list.Add(value);
            }
        }

        return list;
    }
}