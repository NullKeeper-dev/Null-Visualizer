using System.Drawing;
using System.IO;
using System.Windows.Forms;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private AppSettings _settings;
    private IReadOnlyList<AudioDeviceInfo> _devices = Array.Empty<AudioDeviceInfo>();
    private IReadOnlyList<string> _profiles = Array.Empty<string>();
    private readonly Icon _fallbackIcon;
    private readonly Icon? _activeIcon;

    public TrayIconService(AppSettings settings)
    {
        _settings = settings.Clone();
        _menu = new ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true
        };

        _fallbackIcon = LoadIcon("NullVisualizer.ico") ?? SystemIcons.Application;
        _activeIcon = LoadIcon("NullVisualizer.Active.ico");

        _notifyIcon = new NotifyIcon
        {
            Text = "Null Visualizer",
            Visible = true,
            ContextMenuStrip = _menu,
            Icon = _fallbackIcon
        };

        _notifyIcon.DoubleClick += (_, _) => OverlayToggleRequested?.Invoke(!_settings.General.OverlayEnabled);
        RebuildMenu();
    }

    public event Action<bool>? OverlayToggleRequested;

    public event Action? SettingsRequested;

    public event Action<string>? ProfileRequested;

    public event Action<string?>? DeviceRequested;

    public event Action? ExitRequested;

    public void Update(AppSettings settings, IReadOnlyList<AudioDeviceInfo> devices, IReadOnlyList<string> profiles)
    {
        _settings = settings.Clone();
        _devices = devices;
        _profiles = profiles;
        RebuildMenu();
    }

    public void SetActiveState(bool isActive)
    {
        if (_settings.General.ShowAudioLevelInTrayIcon && isActive && _activeIcon is not null)
        {
            _notifyIcon.Icon = _activeIcon;
            return;
        }

        _notifyIcon.Icon = _fallbackIcon;
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();

        var overlayItem = new ToolStripMenuItem("Overlay Enabled")
        {
            Checked = _settings.General.OverlayEnabled
        };
        overlayItem.Click += (_, _) => OverlayToggleRequested?.Invoke(!_settings.General.OverlayEnabled);

        var settingsItem = new ToolStripMenuItem("Settings...");
        settingsItem.Click += (_, _) => SettingsRequested?.Invoke();

        var profilesItem = new ToolStripMenuItem("Config Profiles");
        if (_profiles.Count == 0)
        {
            profilesItem.DropDownItems.Add("(No profiles)").Enabled = false;
        }
        else
        {
            foreach (var profile in _profiles)
            {
                var item = new ToolStripMenuItem(profile)
                {
                    Checked = string.Equals(profile, _settings.ProfileName, StringComparison.OrdinalIgnoreCase)
                };
                item.Click += (_, _) => ProfileRequested?.Invoke(profile);
                profilesItem.DropDownItems.Add(item);
            }
        }

        var devicesItem = new ToolStripMenuItem("Audio Device");
        var defaultDeviceItem = new ToolStripMenuItem("System Default")
        {
            Checked = string.IsNullOrWhiteSpace(_settings.Detection.DeviceId)
        };
        defaultDeviceItem.Click += (_, _) => DeviceRequested?.Invoke(null);
        devicesItem.DropDownItems.Add(defaultDeviceItem);
        devicesItem.DropDownItems.Add(new ToolStripSeparator());

        foreach (var device in _devices)
        {
            var item = new ToolStripMenuItem(device.Name)
            {
                Checked = string.Equals(device.Id, _settings.Detection.DeviceId, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) => DeviceRequested?.Invoke(device.Id);
            devicesItem.DropDownItems.Add(item);
        }

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        _menu.Items.Add(overlayItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(profilesItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(devicesItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);
    }

    private static Icon? LoadIcon(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", fileName);
        return File.Exists(path) ? new Icon(path) : null;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _activeIcon?.Dispose();
        _fallbackIcon.Dispose();
    }
}
