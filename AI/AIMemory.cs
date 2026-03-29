using System.IO;
using System.Text.Json;

namespace CrashQuantLab.AI;

public class AIMemory
{
    private const string FilePath = "ai_memory.json";

    public List<double> CrashHistory { get; set; } = new();
    public List<string> Observations { get; set; } = new();
    public Dictionary<string,string> Knowledge { get; set; } = new();

    public static AIMemory Load()
    {
        if (!File.Exists(FilePath))
            return new AIMemory();

        try
        {
            string json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AIMemory>(json) ?? new AIMemory();
        }
        catch
        {
            return new AIMemory();
        }
    }

    public void Save()
    {
        string json = JsonSerializer.Serialize(this, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(FilePath, json);
    }
}