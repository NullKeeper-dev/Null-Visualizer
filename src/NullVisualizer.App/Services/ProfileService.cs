using System.IO;
using System.Linq;
using System.Text.Json;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class ProfileService
{
    private readonly SettingsService _settingsService;

    public ProfileService(SettingsService settingsService)
    {
        _settingsService = settingsService;
        Directory.CreateDirectory(_settingsService.ProfilesDirectory);
    }

    public IReadOnlyList<string> ListProfiles()
    {
        Directory.CreateDirectory(_settingsService.ProfilesDirectory);
        return Directory
            .EnumerateFiles(_settingsService.ProfilesDirectory, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public void SaveProfile(string profileName, AppSettings settings)
    {
        var filePath = GetProfilePath(profileName);
        var profile = settings.Clone();
        profile.ProfileName = profileName.Trim();
        File.WriteAllText(filePath, JsonSerializer.Serialize(profile, SettingsSerializer.Options));
    }

    public AppSettings? LoadProfile(string profileName)
    {
        var filePath = GetProfilePath(profileName);
        if (!File.Exists(filePath))
        {
            return null;
        }

        return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(filePath), SettingsSerializer.Options);
    }

    public void DeleteProfile(string profileName)
    {
        var filePath = GetProfilePath(profileName);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }

    private string GetProfilePath(string profileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = new string(profileName.Where(c => !invalidChars.Contains(c)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(sanitized))
        {
            sanitized = "Generic";
        }

        return Path.Combine(_settingsService.ProfilesDirectory, $"{sanitized}.json");
    }
}
