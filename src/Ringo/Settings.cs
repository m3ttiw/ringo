using System.Text.Json;

namespace Ringo;

sealed class Settings
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public TimerConfig Last { get; set; } = new();
    public bool Sound { get; set; } = true;
    public bool TrayPromoted { get; set; }

    // %APPDATA%\Ringo on Windows, ~/.config/Ringo on Linux
    static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ringo", "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            // fall back to defaults
        }
        return new Settings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
