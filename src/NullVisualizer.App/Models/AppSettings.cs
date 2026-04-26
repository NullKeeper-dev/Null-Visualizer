using System.Text.Json;
using NullVisualizer.App.Infrastructure;
using NullVisualizer.App.Services;

namespace NullVisualizer.App.Models;

public sealed class AppSettings : ObservableObject
{
    private string _profileName = "Generic";
    private string _version = "1.0.0";
    private DetectionSettings _detection = new();
    private OverlaySettings _overlay = new();
    private GeneralSettings _general = new();

    public string ProfileName
    {
        get => _profileName;
        set => SetProperty(ref _profileName, string.IsNullOrWhiteSpace(value) ? "Generic" : value.Trim());
    }

    public string Version
    {
        get => _version;
        set => SetProperty(ref _version, value);
    }

    public DetectionSettings Detection
    {
        get => _detection;
        set => SetProperty(ref _detection, value);
    }

    public OverlaySettings Overlay
    {
        get => _overlay;
        set => SetProperty(ref _overlay, value);
    }

    public GeneralSettings General
    {
        get => _general;
        set => SetProperty(ref _general, value);
    }

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, SettingsSerializer.Options);
        return JsonSerializer.Deserialize<AppSettings>(json, SettingsSerializer.Options) ?? CreateDefault();
    }

    public static AppSettings CreateDefault()
    {
        var settings = new AppSettings
        {
            ProfileName = "Generic",
            Version = "1.0.0",
            Detection = new DetectionSettings(),
            Overlay = new OverlaySettings(),
            General = new GeneralSettings()
        };

        ColorPresetCatalog.ApplyPreset(settings.Overlay, ColorBlindPreset.Default);
        return settings;
    }

    public static IList<DirectionSensitivitySetting> CreateDefaultSensitivities()
    {
        return new List<DirectionSensitivitySetting>
        {
            new() { Zone = DirectionZone.North, Percent = 100 },
            new() { Zone = DirectionZone.NorthEast, Percent = 100 },
            new() { Zone = DirectionZone.East, Percent = 100 },
            new() { Zone = DirectionZone.SouthEast, Percent = 100 },
            new() { Zone = DirectionZone.South, Percent = 100 },
            new() { Zone = DirectionZone.SouthWest, Percent = 100 },
            new() { Zone = DirectionZone.West, Percent = 100 },
            new() { Zone = DirectionZone.NorthWest, Percent = 100 }
        };
    }
}
