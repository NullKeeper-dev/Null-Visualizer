using System.Text.Json;
using System.Text.Json.Serialization;
using NullVisualizer.App.Infrastructure;

namespace NullVisualizer.App.Services;

public static class SettingsSerializer
{
    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        options.Converters.Add(new JsonStringEnumConverter());
        options.Converters.Add(new JsonColorConverter());
        return options;
    }
}
