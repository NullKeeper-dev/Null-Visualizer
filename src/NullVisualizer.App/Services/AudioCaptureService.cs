using System.Diagnostics;
using NAudio.Dsp;
using NAudio.Wave;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class AudioCaptureService : IDisposable
{
    private const int AnalysisIntervalMs = 16;

    private readonly AudioDeviceService _audioDeviceService;
    private readonly Stopwatch _analysisStopwatch = Stopwatch.StartNew();
    private readonly object _syncRoot = new();

    private WasapiLoopbackCapture? _capture;
    private AppSettings _settings;
    private float[][] _sampleWindow = Array.Empty<float[]>();
    private int _writeIndex;
    private int _windowSampleCount;
    private double _noiseFloorDbfs = -60;
    private bool _activeState;

    public AudioCaptureService(AudioDeviceService audioDeviceService, AppSettings settings)
    {
        _audioDeviceService = audioDeviceService;
        _settings = settings.Clone();
        _audioDeviceService.DevicesChanged += OnDevicesChanged;
        _audioDeviceService.DefaultRenderDeviceChanged += OnDefaultRenderDeviceChanged;
    }

    public event EventHandler<AudioAnalysisSnapshot>? AnalysisAvailable;

    public event EventHandler<bool>? ActiveStateChanged;

    public void Start()
    {
        RestartCapture();
    }

    public void ApplySettings(AppSettings settings)
    {
        lock (_syncRoot)
        {
            var previousDeviceId = _settings.Detection.DeviceId;
            var previousFftSize = _settings.Detection.FftSize;
            _settings = settings.Clone();

            if (_settings.Detection.DeviceId != previousDeviceId || _settings.Detection.FftSize != previousFftSize)
            {
                RestartCapture();
                return;
            }

            if (_capture is not null)
            {
                ResetWindow(_settings.Detection.FftSize, _capture.WaveFormat.Channels);
            }
        }
    }

    private void OnDevicesChanged(object? sender, EventArgs e)
    {
        var selectedDeviceId = _settings.Detection.DeviceId;
        if (!string.IsNullOrWhiteSpace(selectedDeviceId) &&
            !_audioDeviceService.GetActiveRenderDevices().Any(device => string.Equals(device.Id, selectedDeviceId, StringComparison.OrdinalIgnoreCase)))
        {
            _settings.Detection.DeviceId = null;
            RestartCapture();
        }
    }

    private void OnDefaultRenderDeviceChanged(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_settings.Detection.DeviceId))
        {
            RestartCapture();
        }
    }

    private void RestartCapture()
    {
        lock (_syncRoot)
        {
            if (_capture is not null)
            {
                _capture.DataAvailable -= OnDataAvailable;
                _capture.RecordingStopped -= OnRecordingStopped;
                try
                {
                    _capture.StopRecording();
                }
                catch
                {
                }

                _capture.Dispose();
                _capture = null;
            }

            var device = _audioDeviceService.ResolveDevice(_settings.Detection.DeviceId);
            if (device is null)
            {
                return;
            }

            _capture = new WasapiLoopbackCapture(device);
            ResetWindow(_settings.Detection.FftSize, _capture.WaveFormat.Channels);
            _capture.DataAvailable += OnDataAvailable;
            _capture.RecordingStopped += OnRecordingStopped;
            _capture.StartRecording();
        }
    }

    private void ResetWindow(int fftSize, int channels)
    {
        _sampleWindow = Enumerable.Range(0, Math.Max(1, channels)).Select(_ => new float[fftSize]).ToArray();
        _writeIndex = 0;
        _windowSampleCount = 0;
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception is not null)
        {
            RestartCapture();
        }
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        lock (_syncRoot)
        {
            if (_capture is null)
            {
                return;
            }

            var format = _capture.WaveFormat;
            var channels = format.Channels;
            var bytesPerSample = format.BitsPerSample / 8;
            if (bytesPerSample <= 0 || channels <= 0)
            {
                return;
            }

            var frameSize = bytesPerSample * channels;
            var frameCount = e.BytesRecorded / frameSize;

            for (var frame = 0; frame < frameCount; frame++)
            {
                var frameOffset = frame * frameSize;
                for (var channel = 0; channel < channels; channel++)
                {
                    var sampleOffset = frameOffset + (channel * bytesPerSample);
                    _sampleWindow[channel][_writeIndex] = ReadSample(e.Buffer, sampleOffset, format);
                }

                _writeIndex = (_writeIndex + 1) % _sampleWindow[0].Length;
                _windowSampleCount = Math.Min(_windowSampleCount + 1, _sampleWindow[0].Length);
            }

            if (_windowSampleCount < _sampleWindow[0].Length || _analysisStopwatch.ElapsedMilliseconds < AnalysisIntervalMs)
            {
                return;
            }

            _analysisStopwatch.Restart();
            var snapshot = AnalyzeWindow(format.SampleRate);
            if (snapshot is null)
            {
                return;
            }

            AnalysisAvailable?.Invoke(this, snapshot);

            if (snapshot.IsActive != _activeState)
            {
                _activeState = snapshot.IsActive;
                ActiveStateChanged?.Invoke(this, _activeState);
            }
        }
    }

    private AudioAnalysisSnapshot? AnalyzeWindow(int sampleRate)
    {
        var detection = _settings.Detection;
        var fftSize = _sampleWindow[0].Length;
        var log2Size = (int)Math.Log2(fftSize);
        var lowBin = Math.Clamp((int)(detection.FrequencyLowHz / (sampleRate / (double)fftSize)), 1, (fftSize / 2) - 1);
        var highBin = Math.Clamp((int)(detection.FrequencyHighHz / (sampleRate / (double)fftSize)), lowBin, (fftSize / 2) - 1);
        var channelBandLevels = new List<double>(_sampleWindow.Length);
        var sumSquares = 0d;
        var totalSamples = 0;

        foreach (var channelBuffer in _sampleWindow)
        {
            var orderedSamples = CopyOrdered(channelBuffer);
            if (orderedSamples.Length == 0)
            {
                continue;
            }

            var fftBuffer = new Complex[fftSize];

            for (var i = 0; i < orderedSamples.Length; i++)
            {
                var sample = orderedSamples[i];
                sumSquares += sample * sample;
                totalSamples++;

                fftBuffer[i].X = sample * (float)FastFourierTransform.HannWindow(i, fftSize);
                fftBuffer[i].Y = 0;
            }

            FastFourierTransform.FFT(true, log2Size, fftBuffer);

            var bandEnergy = 0d;
            for (var bin = lowBin; bin <= highBin; bin++)
            {
                var real = fftBuffer[bin].X;
                var imaginary = fftBuffer[bin].Y;
                bandEnergy += (real * real) + (imaginary * imaginary);
            }

            var bandRms = Math.Sqrt(bandEnergy / Math.Max(1, highBin - lowBin + 1));
            channelBandLevels.Add(bandRms);
        }

        if (totalSamples == 0)
        {
            return null;
        }

        var rms = Math.Sqrt(sumSquares / totalSamples);
        var levelDbfs = 20 * Math.Log10(Math.Max(rms, 1e-6));

        _noiseFloorDbfs = (_noiseFloorDbfs * 0.96) + (levelDbfs * 0.04);
        var gatedThreshold = detection.NoiseGateEnabled ? Math.Max(detection.ThresholdDbfs, _noiseFloorDbfs + 6) : detection.ThresholdDbfs;
        var isActive = levelDbfs >= gatedThreshold;

        var directions = isActive
            ? DirectionMapper.Map(channelBandLevels, detection)
            : Array.Empty<DirectionSample>();

        isActive &= directions.Count > 0;

        return new AudioAnalysisSnapshot
        {
            IsActive = isActive,
            LevelDbfs = levelDbfs,
            Directions = directions
        };
    }

    private float[] CopyOrdered(float[] source)
    {
        if (_windowSampleCount == 0)
        {
            return Array.Empty<float>();
        }

        if (_windowSampleCount < source.Length)
        {
            return source.Take(_windowSampleCount).ToArray();
        }

        var ordered = new float[source.Length];
        var tailLength = source.Length - _writeIndex;
        Array.Copy(source, _writeIndex, ordered, 0, tailLength);
        Array.Copy(source, 0, ordered, tailLength, _writeIndex);
        return ordered;
    }

    private static float ReadSample(byte[] buffer, int offset, WaveFormat waveFormat)
    {
        var encoding = waveFormat.Encoding;
        var bitsPerSample = waveFormat.BitsPerSample;
        var isFloat = encoding == WaveFormatEncoding.IeeeFloat || (encoding == WaveFormatEncoding.Extensible && bitsPerSample == 32);

        if (isFloat && bitsPerSample == 32)
        {
            return BitConverter.ToSingle(buffer, offset);
        }

        if (bitsPerSample == 16)
        {
            return BitConverter.ToInt16(buffer, offset) / 32768f;
        }

        if (bitsPerSample == 24)
        {
            var sample = buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16);
            if ((sample & 0x800000) != 0)
            {
                sample |= unchecked((int)0xFF000000);
            }

            return sample / 8388608f;
        }

        if (bitsPerSample == 32)
        {
            return BitConverter.ToInt32(buffer, offset) / 2147483648f;
        }

        return 0f;
    }

    public void Dispose()
    {
        _audioDeviceService.DevicesChanged -= OnDevicesChanged;
        _audioDeviceService.DefaultRenderDeviceChanged -= OnDefaultRenderDeviceChanged;

        if (_capture is not null)
        {
            _capture.DataAvailable -= OnDataAvailable;
            _capture.RecordingStopped -= OnRecordingStopped;
            _capture.Dispose();
        }
    }
}
