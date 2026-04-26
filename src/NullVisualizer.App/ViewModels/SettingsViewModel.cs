using System.Collections.ObjectModel;
using NullVisualizer.App.Infrastructure;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private AppSettings _settings;
    private string _overlayHotkeyText;
    private string _settingsHotkeyText;
    private string _profileDraftName;
    private string? _selectedProfile;

    public SettingsViewModel(AppSettings settings)
    {
        _settings = settings;
        _overlayHotkeyText = settings.General.ToggleOverlayHotkey.ToDisplayString();
        _settingsHotkeyText = settings.General.OpenSettingsHotkey.ToDisplayString();
        _profileDraftName = settings.ProfileName;
    }

    public AppSettings Settings
    {
        get => _settings;
        private set => SetProperty(ref _settings, value);
    }

    public ObservableCollection<AudioDeviceInfo> AudioDevices { get; } = new();

    public ObservableCollection<string> Profiles { get; } = new();

    public IEnumerable<IndicatorStyle> IndicatorStyles => Enum.GetValues<IndicatorStyle>();

    public IEnumerable<ColorBlindPreset> ColorPresets => Enum.GetValues<ColorBlindPreset>();

    public IEnumerable<int> FftSizes => new[] { 512, 1024, 2048, 4096 };

    public string OverlayHotkeyText
    {
        get => _overlayHotkeyText;
        set => SetProperty(ref _overlayHotkeyText, value);
    }

    public string SettingsHotkeyText
    {
        get => _settingsHotkeyText;
        set => SetProperty(ref _settingsHotkeyText, value);
    }

    public string ProfileDraftName
    {
        get => _profileDraftName;
        set => SetProperty(ref _profileDraftName, value);
    }

    public string? SelectedProfile
    {
        get => _selectedProfile;
        set => SetProperty(ref _selectedProfile, value);
    }

    public void ReplaceSettings(AppSettings settings)
    {
        Settings = settings;
        OverlayHotkeyText = settings.General.ToggleOverlayHotkey.ToDisplayString();
        SettingsHotkeyText = settings.General.OpenSettingsHotkey.ToDisplayString();
        ProfileDraftName = settings.ProfileName;
    }

    public void UpdateDevices(IEnumerable<AudioDeviceInfo> devices)
    {
        AudioDevices.Clear();
        AudioDevices.Add(new AudioDeviceInfo
        {
            Id = string.Empty,
            Name = "System Default",
            IsDefault = true
        });

        foreach (var device in devices)
        {
            AudioDevices.Add(device);
        }
    }

    public void UpdateProfiles(IEnumerable<string> profiles)
    {
        Profiles.Clear();
        foreach (var profile in profiles)
        {
            Profiles.Add(profile);
        }

        if (!string.IsNullOrWhiteSpace(SelectedProfile) && Profiles.Contains(SelectedProfile))
        {
            return;
        }

        SelectedProfile = Profiles.FirstOrDefault();
    }

    public bool TryApplyHotkeys(out string errorMessage)
    {
        errorMessage = string.Empty;

        if (!HotkeyBinding.TryParse(OverlayHotkeyText, out var overlayHotkey))
        {
            errorMessage = "Overlay hotkey is invalid.";
            return false;
        }

        if (!HotkeyBinding.TryParse(SettingsHotkeyText, out var settingsHotkey))
        {
            errorMessage = "Settings hotkey is invalid.";
            return false;
        }

        Settings.General.ToggleOverlayHotkey = overlayHotkey;
        Settings.General.OpenSettingsHotkey = settingsHotkey;
        Settings.ProfileName = string.IsNullOrWhiteSpace(ProfileDraftName) ? Settings.ProfileName : ProfileDraftName.Trim();
        return true;
    }
}
