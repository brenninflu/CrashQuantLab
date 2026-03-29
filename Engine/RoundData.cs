public class RoundData
{
    public double Crash { get; set; }
    public double AvgVelocity { get; set; }
    public double Duration { get; set; }
    public double StartVelocity { get; set; }
    public List<double> PreviousCrashes { get; set; } = new();
}