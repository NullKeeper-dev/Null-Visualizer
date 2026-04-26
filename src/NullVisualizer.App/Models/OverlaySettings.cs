using System.Windows.Media;
using NullVisualizer.App.Infrastructure;
using MediaColor = System.Windows.Media.Color;

namespace NullVisualizer.App.Models;

public sealed class OverlaySettings : ObservableObject
{
    private double _positionX = 0.5;
    private double _positionY = 0.78;
    private int _scalePercent = 100;
    private double _baseRingOpacity = 0.16;
    private double _idleRingOpacity = 0.12;
    private MediaColor _primaryColor = MediaColor.FromRgb(0x93, 0x49, 0xFF);
    private MediaColor _secondaryColor = MediaColor.FromRgb(0x52, 0xE3, 0xFF);
    private IndicatorStyle _indicatorStyle = IndicatorStyle.Arc;
    private bool _pulseAnimation = true;
    private int _decayMilliseconds = 800;
    private bool _idleRingVisible = true;
    private bool _elevationIndicatorsVisible = true;
    private ColorBlindPreset _colorPreset = ColorBlindPreset.Default;

    public double PositionX
    {
        get => _positionX;
        set => SetProperty(ref _positionX, Math.Clamp(value, 0.05, 0.95));
    }

    public double PositionY
    {
        get => _positionY;
        set => SetProperty(ref _positionY, Math.Clamp(value, 0.05, 0.95));
    }

    public int ScalePercent
    {
        get => _scalePercent;
        set => SetProperty(ref _scalePercent, Math.Clamp(value, 50, 200));
    }

    public double BaseRingOpacity
    {
        get => _baseRingOpacity;
        set => SetProperty(ref _baseRingOpacity, Math.Clamp(value, 0, 1));
    }

    public double IdleRingOpacity
    {
        get => _idleRingOpacity;
        set => SetProperty(ref _idleRingOpacity, Math.Clamp(value, 0, 1));
    }

    public MediaColor PrimaryColor
    {
        get => _primaryColor;
        set
        {
            if (SetProperty(ref _primaryColor, value))
            {
                OnPropertyChanged(nameof(PrimaryColorHex));
            }
        }
    }

    public string PrimaryColorHex
    {
        get => ColorParser.ToHex(PrimaryColor);
        set
        {
            if (ColorParser.TryParse(value, out var color))
            {
                PrimaryColor = color;
            }
        }
    }

    public MediaColor SecondaryColor
    {
        get => _secondaryColor;
        set
        {
            if (SetProperty(ref _secondaryColor, value))
            {
                OnPropertyChanged(nameof(SecondaryColorHex));
            }
        }
    }

    public string SecondaryColorHex
    {
        get => ColorParser.ToHex(SecondaryColor);
        set
        {
            if (ColorParser.TryParse(value, out var color))
            {
                SecondaryColor = color;
            }
        }
    }

    public IndicatorStyle IndicatorStyle
    {
        get => _indicatorStyle;
        set => SetProperty(ref _indicatorStyle, value);
    }

    public bool PulseAnimation
    {
        get => _pulseAnimation;
        set => SetProperty(ref _pulseAnimation, value);
    }

    public int DecayMilliseconds
    {
        get => _decayMilliseconds;
        set => SetProperty(ref _decayMilliseconds, Math.Clamp(value, 200, 2000));
    }

    public bool IdleRingVisible
    {
        get => _idleRingVisible;
        set => SetProperty(ref _idleRingVisible, value);
    }

    public bool ElevationIndicatorsVisible
    {
        get => _elevationIndicatorsVisible;
        set => SetProperty(ref _elevationIndicatorsVisible, value);
    }

    public ColorBlindPreset ColorPreset
    {
        get => _colorPreset;
        set => SetProperty(ref _colorPreset, value);
    }
}
