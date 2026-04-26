using System.Windows;
using Microsoft.Win32;
using NullVisualizer.App.Models;
using NullVisualizer.App.ViewModels;
using NullVisualizer.App.Views;
using FileOpenDialog = Microsoft.Win32.OpenFileDialog;
using FileSaveDialog = Microsoft.Win32.SaveFileDialog;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace NullVisualizer.App.Services;

public sealed class AppController : IDisposable
{
    private readonly SettingsService _settingsService = new();
    private readonly StartupService _startupService = new();
    private readonly AudioDeviceService _audioDeviceService = new();
    private readonly AppSettings _defaultSettings = AppSettings.CreateDefault();

    private ProfileService? _profileService;
    private AudioCaptureService? _audioCaptureService;
    private GlobalHotkeyService? _hotkeyService;
    private TrayIconService? _trayIconService;
    private OverlayWindow? _overlayWindow;
    private SettingsWindow? _settingsWindow;
    private SettingsViewModel? _settingsViewModel;
    private AppSettings _settings = AppSettings.CreateDefault();

    public void Start(string[]? args = null)
    {
        var forceMinimized = args?.Any(arg =>
            string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(arg, "/minimized", StringComparison.OrdinalIgnoreCase)) == true;

        _profileService = new ProfileService(_settingsService);
        _settings = _settingsService.Load();
        EnsureDefaultProfile();

        _overlayWindow = new OverlayWindow(_settings);
        if (_settings.General.OverlayEnabled)
        {
            _overlayWindow.ShowOverlay();
        }

        _audioCaptureService = new AudioCaptureService(_audioDeviceService, _settings);
        _audioCaptureService.AnalysisAvailable += OnAnalysisAvailable;
        _audioCaptureService.ActiveStateChanged += OnActiveStateChanged;
        _audioCaptureService.Start();

        _hotkeyService = new GlobalHotkeyService();
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        _hotkeyService.UpdateBindings(_settings.General.ToggleOverlayHotkey, _settings.General.OpenSettingsHotkey);

        _trayIconService = new TrayIconService(_settings);
        _trayIconService.OverlayToggleRequested += SetOverlayEnabled;
        _trayIconService.SettingsRequested += OpenSettings;
        _trayIconService.ProfileRequested += LoadProfile;
        _trayIconService.DeviceRequested += SetAudioDevice;
        _trayIconService.ExitRequested += Exit;

        _audioDeviceService.DevicesChanged += OnDevicesChanged;
        RefreshShellState();
        _startupService.Apply(_settings.General.LaunchAtStartup);

        if (!forceMinimized && !_settings.General.StartMinimizedToTray)
        {
            OpenSettings();
        }
    }

    private void EnsureDefaultProfile()
    {
        if (_profileService is null)
        {
            return;
        }

        if (!_profileService.ListProfiles().Any())
        {
            _profileService.SaveProfile("Generic", _defaultSettings);
        }
    }

    private void OnDevicesChanged(object? sender, EventArgs e)
    {
        WpfApplication.Current.Dispatcher.Invoke(RefreshShellState);
    }

    private void OnAnalysisAvailable(object? sender, AudioAnalysisSnapshot snapshot)
    {
        WpfApplication.Current.Dispatcher.BeginInvoke(() => _overlayWindow?.ApplySnapshot(snapshot));
    }

    private void OnActiveStateChanged(object? sender, bool isActive)
    {
        WpfApplication.Current.Dispatcher.BeginInvoke(() => _trayIconService?.SetActiveState(isActive));
    }

    private void OnHotkeyPressed(object? sender, HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.ToggleOverlay:
                SetOverlayEnabled(!_settings.General.OverlayEnabled);
                break;
            case HotkeyAction.OpenSettings:
                OpenSettings();
                break;
        }
    }

    private void RefreshShellState()
    {
        var devices = _audioDeviceService.GetActiveRenderDevices();
        var profiles = _profileService?.ListProfiles() ?? Array.Empty<string>();

        _trayIconService?.Update(_settings, devices, profiles);
        if (_settingsViewModel is not null)
        {
            _settingsViewModel.UpdateDevices(devices);
            _settingsViewModel.UpdateProfiles(profiles);
        }
    }

    private void SetAudioDevice(string? deviceId)
    {
        _settings.Detection.DeviceId = string.IsNullOrWhiteSpace(deviceId) ? null : deviceId;
        PersistAndApply();
    }

    private void SetOverlayEnabled(bool isEnabled)
    {
        _settings.General.OverlayEnabled = isEnabled;
        PersistAndApply();
    }

    private void PersistAndApply()
    {
        _settingsService.Save(_settings);
        _startupService.Apply(_settings.General.LaunchAtStartup);
        _audioCaptureService?.ApplySettings(_settings);
        _hotkeyService?.UpdateBindings(_settings.General.ToggleOverlayHotkey, _settings.General.OpenSettingsHotkey);
        _overlayWindow?.ApplySettings(_settings);

        if (_settings.General.OverlayEnabled)
        {
            _overlayWindow?.ShowOverlay();
        }
        else
        {
            _overlayWindow?.HideOverlay();
        }

        RefreshShellState();
    }

    private void OpenSettings()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            _settingsWindow.Focus();
            return;
        }

        _settingsViewModel = new SettingsViewModel(_settings.Clone());
        _settingsViewModel.UpdateDevices(_audioDeviceService.GetActiveRenderDevices());
        _settingsViewModel.UpdateProfiles(_profileService?.ListProfiles() ?? Array.Empty<string>());

        _settingsWindow = new SettingsWindow(_settingsViewModel);
        _settingsWindow.SaveRequested += OnSettingsSaveRequested;
        _settingsWindow.SaveProfileRequested += OnSaveProfileRequested;
        _settingsWindow.LoadProfileRequested += OnLoadProfileRequested;
        _settingsWindow.DeleteProfileRequested += OnDeleteProfileRequested;
        _settingsWindow.ExportRequested += OnExportRequested;
        _settingsWindow.ImportRequested += OnImportRequested;
        _settingsWindow.LinkRequested += OnLinkRequested;
        _settingsWindow.Closed += (_, _) =>
        {
            _settingsWindow = null;
            _settingsViewModel = null;
        };

        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    private void OnSettingsSaveRequested(object? sender, AppSettings editedSettings)
    {
        _settings = editedSettings.Clone();
        PersistAndApply();
        _settingsWindow?.Close();
    }

    private void OnSaveProfileRequested(object? sender, string profileName)
    {
        if (string.IsNullOrWhiteSpace(profileName) || _profileService is null || _settingsViewModel is null)
        {
            return;
        }

        if (!_settingsViewModel.TryApplyHotkeys(out var error))
        {
            WpfMessageBox.Show(error, "Null Visualizer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _profileService.SaveProfile(profileName, _settingsViewModel.Settings);
        _settingsViewModel.Settings.ProfileName = profileName.Trim();
        RefreshShellState();
    }

    private void OnLoadProfileRequested(object? sender, string profileName)
    {
        var profile = _profileService?.LoadProfile(profileName);
        if (profile is null || _settingsViewModel is null)
        {
            return;
        }

        _settingsViewModel.ReplaceSettings(profile.Clone());
    }

    private void OnDeleteProfileRequested(object? sender, string profileName)
    {
        if (_profileService is null || string.IsNullOrWhiteSpace(profileName) || string.Equals(profileName, "Generic", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _profileService.DeleteProfile(profileName);
        RefreshShellState();
    }

    private void LoadProfile(string profileName)
    {
        var profile = _profileService?.LoadProfile(profileName);
        if (profile is null)
        {
            return;
        }

        _settings = profile;
        PersistAndApply();

        if (_settingsViewModel is not null)
        {
            _settingsViewModel.ReplaceSettings(_settings.Clone());
        }
    }

    private void OnExportRequested(object? sender, EventArgs e)
    {
        if (_settingsViewModel is null)
        {
            return;
        }

        if (!_settingsViewModel.TryApplyHotkeys(out var error))
        {
            WpfMessageBox.Show(error, "Null Visualizer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new FileSaveDialog
        {
            Title = "Export Null Visualizer Config",
            Filter = "JSON files (*.json)|*.json",
            FileName = $"{_settingsViewModel.Settings.ProfileName}.json"
        };

        if (dialog.ShowDialog() == true)
        {
            _settingsService.Export(_settingsViewModel.Settings, dialog.FileName);
        }
    }

    private void OnImportRequested(object? sender, EventArgs e)
    {
        var dialog = new FileOpenDialog
        {
            Title = "Import Null Visualizer Config",
            Filter = "JSON files (*.json)|*.json"
        };

        if (dialog.ShowDialog() != true || _settingsViewModel is null)
        {
            return;
        }

        var imported = _settingsService.Import(dialog.FileName);
        _settingsViewModel.ReplaceSettings(imported.Clone());
    }

    private static void OnLinkRequested(object? sender, string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url)
            {
                UseShellExecute = true
            });
        }
        catch
        {
        }
    }

    public void Exit()
    {
        Dispose();
        WpfApplication.Current.Shutdown();
    }

    public void Dispose()
    {
        _audioDeviceService.DevicesChanged -= OnDevicesChanged;

        if (_audioCaptureService is not null)
        {
            _audioCaptureService.AnalysisAvailable -= OnAnalysisAvailable;
            _audioCaptureService.ActiveStateChanged -= OnActiveStateChanged;
            _audioCaptureService.Dispose();
        }

        if (_hotkeyService is not null)
        {
            _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
            _hotkeyService.Dispose();
        }

        _trayIconService?.Dispose();
        _overlayWindow?.Close();
        _settingsWindow?.Close();
        _audioDeviceService.Dispose();
    }
}
