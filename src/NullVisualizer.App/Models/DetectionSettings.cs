using NullVisualizer.App.Infrastructure;

namespace NullVisualizer.App.Models;

public sealed class DetectionSettings : ObservableObject
{
    private double _thresholdDbfs = -30;
    private int _frequencyLowHz = 200;
    private int _frequencyHighHz = 8000;
    private bool _noiseGateEnabled = true;
    private string? _deviceId;
    private int _fftSize = 1024;

    public double ThresholdDbfs
    {
        get => _thresholdDbfs;
        set => SetProperty(ref _thresholdDbfs, Math.Clamp(value, -60, 0));
    }

    public int FrequencyLowHz
    {
        get => _frequencyLowHz;
        set => SetProperty(ref _frequencyLowHz, Math.Clamp(value, 20, 2000));
    }

    public int FrequencyHighHz
    {
        get => _frequencyHighHz;
        set => SetProperty(ref _frequencyHighHz, Math.Clamp(value, 1000, 20000));
    }

    public bool NoiseGateEnabled
    {
        get => _noiseGateEnabled;
        set => SetProperty(ref _noiseGateEnabled, value);
    }

    public string? DeviceId
    {
        get => _deviceId;
        set => SetProperty(ref _deviceId, string.IsNullOrWhiteSpace(value) ? null : value);
    }

    public int FftSize
    {
        get => _fftSize;
        set => SetProperty(ref _fftSize, value is 512 or 1024 or 2048 or 4096 ? value : 1024);
    }

    public IList<DirectionSensitivitySetting> DirectionSensitivities { get; set; } =
        AppSettings.CreateDefaultSensitivities();
}
