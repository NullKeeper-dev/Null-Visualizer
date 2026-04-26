using System.IO;
using System.Text.Json;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class SettingsService
{
    public SettingsService()
    {
        Directory.CreateDirectory(AppDataDirectory);
        Directory.CreateDirectory(ConfigDirectory);
        Directory.CreateDirectory(ProfilesDirectory);
    }

    public string AppDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NullVisualizer");

    public string ConfigDirectory => Path.Combine(AppDataDirectory, "config");

    public string ProfilesDirectory => Path.Combine(AppDataDirectory, "profiles");

    public string SettingsPath => Path.Combine(ConfigDirectory, "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                var defaults = AppSettings.CreateDefault();
                Save(defaults);
                return defaults;
            }

            var json = File.ReadAllText(SettingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, SettingsSerializer.Options) ?? AppSettings.CreateDefault();
        }
        catch
        {
            return AppSettings.CreateDefault();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(ConfigDirectory);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, SettingsSerializer.Options));
    }

    public void Export(AppSettings settings, string filePath)
    {
        File.WriteAllText(filePath, JsonSerializer.Serialize(settings, SettingsSerializer.Options));
    }

    public AppSettings Import(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<AppSettings>(json, SettingsSerializer.Options) ?? AppSettings.CreateDefault();
    }
}
