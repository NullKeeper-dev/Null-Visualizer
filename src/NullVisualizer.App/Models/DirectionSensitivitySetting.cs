using NullVisualizer.App.Infrastructure;

namespace NullVisualizer.App.Models;

public sealed class DirectionSensitivitySetting : ObservableObject
{
    private double _percent = 100;

    public DirectionZone Zone { get; set; }

    public string Label => Zone switch
    {
        DirectionZone.North => "N",
        DirectionZone.NorthEast => "NE",
        DirectionZone.East => "E",
        DirectionZone.SouthEast => "SE",
        DirectionZone.South => "S",
        DirectionZone.SouthWest => "SW",
        DirectionZone.West => "W",
        DirectionZone.NorthWest => "NW",
        DirectionZone.Up => "UP",
        DirectionZone.Down => "DOWN",
        _ => Zone.ToString()
    };

    public double Percent
    {
        get => _percent;
        set => SetProperty(ref _percent, Math.Clamp(value, 0, 200));
    }
}
