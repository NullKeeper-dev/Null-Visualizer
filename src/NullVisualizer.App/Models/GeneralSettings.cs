using NullVisualizer.App.Infrastructure;

namespace NullVisualizer.App.Models;

public sealed class GeneralSettings : ObservableObject
{
    private bool _launchAtStartup;
    private bool _startMinimizedToTray = true;
    private bool _showAudioLevelInTrayIcon = true;
    private bool _overlayEnabled = true;
    private HotkeyBinding _toggleOverlayHotkey = HotkeyBinding.DefaultOverlay();
    private HotkeyBinding _openSettingsHotkey = HotkeyBinding.DefaultSettings();

    public bool LaunchAtStartup
    {
        get => _launchAtStartup;
        set => SetProperty(ref _launchAtStartup, value);
    }

    public bool StartMinimizedToTray
    {
        get => _startMinimizedToTray;
        set => SetProperty(ref _startMinimizedToTray, value);
    }

    public bool ShowAudioLevelInTrayIcon
    {
        get => _showAudioLevelInTrayIcon;
        set => SetProperty(ref _showAudioLevelInTrayIcon, value);
    }

    public bool OverlayEnabled
    {
        get => _overlayEnabled;
        set => SetProperty(ref _overlayEnabled, value);
    }

    public HotkeyBinding ToggleOverlayHotkey
    {
        get => _toggleOverlayHotkey;
        set => SetProperty(ref _toggleOverlayHotkey, value);
    }

    public HotkeyBinding OpenSettingsHotkey
    {
        get => _openSettingsHotkey;
        set => SetProperty(ref _openSettingsHotkey, value);
    }
}
