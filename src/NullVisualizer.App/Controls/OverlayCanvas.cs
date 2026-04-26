using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using NullVisualizer.App.Models;
using MediaBrush = System.Windows.Media.Brush;
using MediaColor = System.Windows.Media.Color;
using MediaPen = System.Windows.Media.Pen;
using MediaPoint = System.Windows.Point;
using MediaSize = System.Windows.Size;
using WpfFlowDirection = System.Windows.FlowDirection;

namespace NullVisualizer.App.Controls;

public sealed class OverlayCanvas : FrameworkElement
{
    private readonly Dictionary<DirectionZone, VisualState> _states = new();
    private AppSettings _settings = AppSettings.CreateDefault();
    private bool _lastActive;

    public OverlayCanvas()
    {
        IsHitTestVisible = false;
        SnapsToDevicePixels = true;
        CompositionTarget.Rendering += OnRendering;
        Unloaded += (_, _) => CompositionTarget.Rendering -= OnRendering;
    }

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings.Clone();
        InvalidateVisual();
    }

    public void ApplySnapshot(AudioAnalysisSnapshot snapshot)
    {
        _lastActive = snapshot.IsActive;
        var now = DateTime.UtcNow;

        foreach (var sample in snapshot.Directions)
        {
            _states[sample.Zone] = new VisualState
            {
                Intensity = sample.Intensity,
                LastUpdateUtc = now
            };
        }

        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (!_settings.General.OverlayEnabled)
        {
            return;
        }

        var scale = _settings.Overlay.ScalePercent / 100d;
        var radius = 88d * scale;
        var center = new MediaPoint(RenderSize.Width * _settings.Overlay.PositionX, RenderSize.Height * _settings.Overlay.PositionY);
        var active = GetActiveStates();

        if (!active.Any() && !_settings.Overlay.IdleRingVisible)
        {
            return;
        }

        DrawHudBase(drawingContext, center, radius);

        if (!active.Any())
        {
            return;
        }

        var pulse = _settings.Overlay.PulseAnimation && _lastActive
            ? 0.85 + (Math.Sin(DateTime.UtcNow.TimeOfDay.TotalMilliseconds / 150d) * 0.15)
            : 1.0;

        foreach (var (zone, intensity) in active)
        {
            DrawDirection(drawingContext, center, radius, zone, intensity * pulse, _settings.Overlay.IndicatorStyle);
        }

        if (_settings.Overlay.ElevationIndicatorsVisible)
        {
            DrawElevation(drawingContext, center, radius, DirectionZone.Up, pulse);
            DrawElevation(drawingContext, center, radius, DirectionZone.Down, pulse);
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_states.Count > 0)
        {
            InvalidateVisual();
        }
    }

    private IReadOnlyList<(DirectionZone Zone, double Intensity)> GetActiveStates()
    {
        var now = DateTime.UtcNow;
        var decay = _settings.Overlay.DecayMilliseconds;
        var active = new List<(DirectionZone Zone, double Intensity)>();

        foreach (var zone in _states.Keys.ToList())
        {
            var state = _states[zone];
            var elapsedMs = (now - state.LastUpdateUtc).TotalMilliseconds;
            var intensity = state.Intensity * Math.Max(0, 1 - (elapsedMs / decay));
            if (intensity <= 0.01)
            {
                _states.Remove(zone);
                continue;
            }

            active.Add((zone, intensity));
        }

        return active;
    }

    private void DrawHudBase(DrawingContext dc, MediaPoint center, double radius)
    {
        var idleOpacity = _settings.Overlay.IdleRingOpacity;
        var baseOpacity = _settings.Overlay.BaseRingOpacity;
        var idleBrush = new SolidColorBrush(MediaColor.FromArgb((byte)(idleOpacity * 255), 22, 39, 66));
        var baseBrush = new SolidColorBrush(MediaColor.FromArgb((byte)(baseOpacity * 180), 8, 18, 34));
        var tickBrush = new SolidColorBrush(MediaColor.FromArgb((byte)(baseOpacity * 255), 82, 227, 255));

        dc.DrawEllipse(null, new MediaPen(idleBrush, 2.5), center, radius, radius);
        dc.DrawEllipse(null, new MediaPen(baseBrush, 22), center, radius - 3, radius - 3);
        dc.DrawEllipse(null, new MediaPen(new SolidColorBrush(MediaColor.FromArgb((byte)(baseOpacity * 160), 40, 59, 92)), 1.4), center, radius * 0.7, radius * 0.7);

        for (var i = 0; i < 8; i++)
        {
            var angle = (-90 + (i * 45)) * Math.PI / 180d;
            var start = new MediaPoint(center.X + Math.Cos(angle) * (radius - 12), center.Y + Math.Sin(angle) * (radius - 12));
            var end = new MediaPoint(center.X + Math.Cos(angle) * (radius + 10), center.Y + Math.Sin(angle) * (radius + 10));
            dc.DrawLine(new MediaPen(tickBrush, 1), start, end);
        }

        var label = new FormattedText(
            "NULL",
            CultureInfo.InvariantCulture,
            WpfFlowDirection.LeftToRight,
            new Typeface("Segoe UI Semibold"),
            Math.Max(9, radius * 0.12),
            new SolidColorBrush(MediaColor.FromArgb((byte)(baseOpacity * 255), 145, 164, 199)),
            1.0);

        dc.DrawText(label, new MediaPoint(center.X - (label.Width / 2), center.Y - (label.Height / 2)));
    }

    private void DrawDirection(DrawingContext dc, MediaPoint center, double radius, DirectionZone zone, double intensity, IndicatorStyle style)
    {
        if (zone is DirectionZone.Up or DirectionZone.Down)
        {
            return;
        }

        var angle = GetAngle(zone);
        var brush = BuildBrush(angle, intensity);
        var glowBrush = BuildBrush(angle, intensity * 0.45);

        switch (style)
        {
            case IndicatorStyle.Dot:
                DrawDot(dc, center, radius, angle, intensity, brush, glowBrush);
                break;
            case IndicatorStyle.Arrow:
                DrawArrow(dc, center, radius, angle, intensity, brush, glowBrush);
                break;
            case IndicatorStyle.Triangle:
                DrawTriangle(dc, center, radius, angle, intensity, brush, glowBrush);
                break;
            default:
                DrawArc(dc, center, radius, angle - 16, angle + 16, intensity, brush, glowBrush);
                break;
        }
    }

    private void DrawArc(DrawingContext dc, MediaPoint center, double radius, double startAngle, double endAngle, double intensity, MediaBrush brush, MediaBrush glowBrush)
    {
        var geometry = CreateArcGeometry(center, radius, startAngle, endAngle);
        dc.DrawGeometry(null, new MediaPen(glowBrush, 14 + (intensity * 10)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geometry);
        dc.DrawGeometry(null, new MediaPen(brush, 5 + (intensity * 5)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geometry);
    }

    private void DrawDot(DrawingContext dc, MediaPoint center, double radius, double angle, double intensity, MediaBrush brush, MediaBrush glowBrush)
    {
        var point = PolarPoint(center, radius, angle);
        var dotSize = 10 + (12 * intensity);
        dc.DrawEllipse(glowBrush, null, point, dotSize, dotSize);
        dc.DrawEllipse(brush, null, point, dotSize * 0.55, dotSize * 0.55);
    }

    private void DrawTriangle(DrawingContext dc, MediaPoint center, double radius, double angle, double intensity, MediaBrush brush, MediaBrush glowBrush)
    {
        var outer = PolarPoint(center, radius + 18, angle);
        var left = PolarPoint(center, radius - 4, angle - 9);
        var right = PolarPoint(center, radius - 4, angle + 9);

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(outer, true, true);
            context.LineTo(left, true, false);
            context.LineTo(right, true, false);
        }

        geometry.Freeze();
        dc.DrawGeometry(glowBrush, null, geometry);
        dc.DrawGeometry(brush, new MediaPen(brush, 1), geometry);
    }

    private void DrawArrow(DrawingContext dc, MediaPoint center, double radius, double angle, double intensity, MediaBrush brush, MediaBrush glowBrush)
    {
        var tail = PolarPoint(center, radius - 24, angle);
        var head = PolarPoint(center, radius + 10, angle);
        var left = PolarPoint(head, 12 + (intensity * 8), angle + 145);
        var right = PolarPoint(head, 12 + (intensity * 8), angle - 145);
        dc.DrawLine(new MediaPen(glowBrush, 10), tail, head);
        dc.DrawLine(new MediaPen(brush, 4), tail, head);
        dc.DrawLine(new MediaPen(brush, 4), head, left);
        dc.DrawLine(new MediaPen(brush, 4), head, right);
    }

    private void DrawElevation(DrawingContext dc, MediaPoint center, double radius, DirectionZone zone, double pulse)
    {
        if (!_states.TryGetValue(zone, out var state))
        {
            return;
        }

        var elapsed = (DateTime.UtcNow - state.LastUpdateUtc).TotalMilliseconds;
        var intensity = state.Intensity * Math.Max(0, 1 - (elapsed / _settings.Overlay.DecayMilliseconds));
        if (intensity <= 0.01)
        {
            return;
        }

        var brush = BuildBrush(zone == DirectionZone.Up ? -90 : 90, intensity * pulse);
        var y = zone == DirectionZone.Up ? center.Y - radius - 30 : center.Y + radius + 30;
        var point = new MediaPoint(center.X, y);
        dc.DrawEllipse(brush, null, point, 8 + (intensity * 8), 8 + (intensity * 8));
    }

    private MediaBrush BuildBrush(double angle, double intensity)
    {
        var radians = angle * Math.PI / 180d;
        var dx = Math.Cos(radians);
        var dy = Math.Sin(radians);
        return new LinearGradientBrush(
            MediaColor.FromArgb((byte)(Math.Clamp(intensity, 0.15, 1) * 255), _settings.Overlay.PrimaryColor.R, _settings.Overlay.PrimaryColor.G, _settings.Overlay.PrimaryColor.B),
            MediaColor.FromArgb((byte)(Math.Clamp(intensity, 0.15, 1) * 255), _settings.Overlay.SecondaryColor.R, _settings.Overlay.SecondaryColor.G, _settings.Overlay.SecondaryColor.B),
            new MediaPoint(0.5 - (dx * 0.5), 0.5 - (dy * 0.5)),
            new MediaPoint(0.5 + (dx * 0.5), 0.5 + (dy * 0.5)));
    }

    private static StreamGeometry CreateArcGeometry(MediaPoint center, double radius, double startAngle, double endAngle)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        var start = PolarPoint(center, radius, startAngle);
        var end = PolarPoint(center, radius, endAngle);
        context.BeginFigure(start, false, false);
        context.ArcTo(end, new MediaSize(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
        geometry.Freeze();
        return geometry;
    }

    private static MediaPoint PolarPoint(MediaPoint center, double radius, double angle)
    {
        var radians = angle * Math.PI / 180d;
        return new MediaPoint(
            center.X + (Math.Cos(radians) * radius),
            center.Y + (Math.Sin(radians) * radius));
    }

    private static double GetAngle(DirectionZone zone)
    {
        return zone switch
        {
            DirectionZone.North => -90,
            DirectionZone.NorthEast => -45,
            DirectionZone.East => 0,
            DirectionZone.SouthEast => 45,
            DirectionZone.South => 90,
            DirectionZone.SouthWest => 135,
            DirectionZone.West => 180,
            DirectionZone.NorthWest => 225,
            DirectionZone.Up => -90,
            DirectionZone.Down => 90,
            _ => -90
        };
    }

    private sealed class VisualState
    {
        public double Intensity { get; init; }

        public DateTime LastUpdateUtc { get; init; }
    }
}
