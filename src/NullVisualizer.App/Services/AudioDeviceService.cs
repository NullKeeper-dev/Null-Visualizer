using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class AudioDeviceService : IDisposable
{
    private readonly MMDeviceEnumerator _enumerator;
    private readonly NotificationClient _notificationClient;

    public AudioDeviceService()
    {
        _enumerator = new MMDeviceEnumerator();
        _notificationClient = new NotificationClient(this);
        _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
    }

    public event EventHandler? DevicesChanged;

    public event EventHandler? DefaultRenderDeviceChanged;

    public IReadOnlyList<AudioDeviceInfo> GetActiveRenderDevices()
    {
        var defaultId = GetDefaultDeviceId();
        return _enumerator
            .EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Select(device => new AudioDeviceInfo
            {
                Id = device.ID,
                Name = device.FriendlyName,
                IsDefault = string.Equals(device.ID, defaultId, StringComparison.OrdinalIgnoreCase)
            })
            .OrderByDescending(device => device.IsDefault)
            .ThenBy(device => device.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public MMDevice? ResolveDevice(string? deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId))
        {
            return GetDefaultDevice();
        }

        try
        {
            return _enumerator.GetDevice(deviceId);
        }
        catch
        {
            return GetDefaultDevice();
        }
    }

    public string? GetDefaultDeviceId()
    {
        try
        {
            return _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).ID;
        }
        catch
        {
            return null;
        }
    }

    private MMDevice? GetDefaultDevice()
    {
        try
        {
            return _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        }
        catch
        {
            return null;
        }
    }

    private sealed class NotificationClient(AudioDeviceService owner) : IMMNotificationClient
    {
        public void OnDeviceStateChanged(string deviceId, DeviceState newState)
        {
            owner.DevicesChanged?.Invoke(owner, EventArgs.Empty);
        }

        public void OnDeviceAdded(string pwstrDeviceId)
        {
            owner.DevicesChanged?.Invoke(owner, EventArgs.Empty);
        }

        public void OnDeviceRemoved(string deviceId)
        {
            owner.DevicesChanged?.Invoke(owner, EventArgs.Empty);
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Multimedia)
            {
                owner.DefaultRenderDeviceChanged?.Invoke(owner, EventArgs.Empty);
                owner.DevicesChanged?.Invoke(owner, EventArgs.Empty);
            }
        }

        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
        {
            owner.DevicesChanged?.Invoke(owner, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
        _enumerator.Dispose();
    }
}
