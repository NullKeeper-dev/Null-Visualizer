using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public static class DirectionMapper
{
    public static IReadOnlyList<DirectionSample> Map(
        IReadOnlyList<double> channelEnergies,
        DetectionSettings detectionSettings)
    {
        if (channelEnergies.Count == 0)
        {
            return Array.Empty<DirectionSample>();
        }

        var zoneMap = InitializeMap();

        if (channelEnergies.Count == 1)
        {
            zoneMap[DirectionZone.North] = channelEnergies[0];
        }
        else if (channelEnergies.Count == 2)
        {
            MapStereo(channelEnergies, zoneMap);
        }
        else
        {
            MapMultichannel(channelEnergies, zoneMap);
        }

        ApplySensitivity(zoneMap, detectionSettings);

        var peak = zoneMap.Values.DefaultIfEmpty().Max();
        if (peak <= 0)
        {
            return Array.Empty<DirectionSample>();
        }

        return zoneMap
            .Where(pair => pair.Value > peak * 0.15)
            .Select(pair => new DirectionSample
            {
                Zone = pair.Key,
                Intensity = Math.Clamp(pair.Value / peak, 0, 1)
            })
            .OrderByDescending(sample => sample.Intensity)
            .ToList();
    }

    private static Dictionary<DirectionZone, double> InitializeMap()
    {
        return Enum.GetValues<DirectionZone>().ToDictionary(zone => zone, _ => 0d);
    }

    private static void MapStereo(IReadOnlyList<double> channelEnergies, IDictionary<DirectionZone, double> zones)
    {
        var left = channelEnergies[0];
        var right = channelEnergies[1];
        var total = Math.Max(left + right, 1e-6);
        var pan = (right - left) / total;
        var centerWeight = Math.Max(0, 1 - Math.Abs(pan));

        zones[DirectionZone.West] = Math.Max(0, -pan) * total;
        zones[DirectionZone.East] = Math.Max(0, pan) * total;
        zones[DirectionZone.North] = centerWeight * total * 0.8;
        zones[DirectionZone.NorthWest] = Math.Max(0, -pan) * total * 0.65;
        zones[DirectionZone.NorthEast] = Math.Max(0, pan) * total * 0.65;
    }

    private static void MapMultichannel(IReadOnlyList<double> energies, IDictionary<DirectionZone, double> zones)
    {
        var fl = GetChannel(energies, 0);
        var fr = GetChannel(energies, 1);
        var fc = energies.Count > 2 ? GetChannel(energies, 2) : 0;
        var lfe = energies.Count > 3 ? GetChannel(energies, 3) : 0;
        var backLeft = 0d;
        var backRight = 0d;
        var sideLeft = 0d;
        var sideRight = 0d;

        if (energies.Count >= 8)
        {
            backLeft = GetChannel(energies, 4);
            backRight = GetChannel(energies, 5);
            sideLeft = GetChannel(energies, 6);
            sideRight = GetChannel(energies, 7);
        }
        else
        {
            sideLeft = energies.Count > 4 ? GetChannel(energies, 4) : 0;
            sideRight = energies.Count > 5 ? GetChannel(energies, 5) : 0;
        }

        zones[DirectionZone.North] = (fc * 1.2) + ((fl + fr) * 0.25);
        zones[DirectionZone.NorthWest] = fl * 0.9;
        zones[DirectionZone.NorthEast] = fr * 0.9;
        zones[DirectionZone.West] = (fl * 0.45) + (sideLeft * 0.9);
        zones[DirectionZone.East] = (fr * 0.45) + (sideRight * 0.9);
        zones[DirectionZone.SouthWest] = (sideLeft * 0.55) + (backLeft * 0.95);
        zones[DirectionZone.SouthEast] = (sideRight * 0.55) + (backRight * 0.95);
        zones[DirectionZone.South] = ((backLeft + backRight) * 0.6) + ((sideLeft + sideRight) * 0.3);

        if (energies.Count > 8)
        {
            zones[DirectionZone.Up] = GetAverage(energies.Skip(8).Take(2));
        }

        if (energies.Count > 10)
        {
            zones[DirectionZone.Down] = GetAverage(energies.Skip(10).Take(2));
        }

        zones[DirectionZone.North] += lfe * 0.08;
    }

    private static void ApplySensitivity(IDictionary<DirectionZone, double> zones, DetectionSettings settings)
    {
        var sensitivityLookup = settings.DirectionSensitivities.ToDictionary(item => item.Zone, item => item.Percent / 100.0);
        foreach (var zone in zones.Keys.ToList())
        {
            var multiplier = sensitivityLookup.TryGetValue(zone, out var value) ? value : 1.0;
            zones[zone] *= multiplier;
        }
    }

    private static double GetChannel(IReadOnlyList<double> energies, int index)
    {
        return index >= 0 && index < energies.Count ? energies[index] : 0d;
    }

    private static double GetAverage(IEnumerable<double> values)
    {
        var list = values.ToList();
        return list.Count == 0 ? 0 : list.Average();
    }
}
