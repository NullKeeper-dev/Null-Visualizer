namespace NullVisualizer.App.Models;

public sealed class AudioAnalysisSnapshot
{
    public required bool IsActive { get; init; }

    public required double LevelDbfs { get; init; }

    public required IReadOnlyList<DirectionSample> Directions { get; init; }
}
