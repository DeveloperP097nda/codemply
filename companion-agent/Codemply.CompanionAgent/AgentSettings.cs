using System.Text.Json;
using System.Text.Json.Serialization;

namespace Codemply.CompanionAgent;

public record AgentSettings
{
    public string ApiBaseUrl { get; set; } = "http://localhost:5293";

    public string? Token { get; set; }

    public string? DeviceName { get; set; }

    public string? WatchedPath { get; set; }

    [JsonIgnore]
    public bool IsPaired => !string.IsNullOrWhiteSpace(Token);

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Codemply",
        "companion.json");

    public static AgentSettings Load()
    {
        try
        {
            return File.Exists(FilePath)
                ? JsonSerializer.Deserialize<AgentSettings>(File.ReadAllText(FilePath))
                  ?? new AgentSettings()
                : new AgentSettings();
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            return new AgentSettings();
        }
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(FilePath)!;

        Directory.CreateDirectory(directory);

        File.WriteAllText(
            FilePath,
            JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
