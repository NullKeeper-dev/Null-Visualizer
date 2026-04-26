using System.Text;
using System.Windows.Input;

namespace NullVisualizer.App.Models;

public sealed class HotkeyBinding
{
    public bool Control { get; set; }

    public bool Alt { get; set; }

    public bool Shift { get; set; }

    public bool Windows { get; set; }

    public Key Key { get; set; }

    public string ToDisplayString()
    {
        var builder = new StringBuilder();

        if (Control)
        {
            builder.Append("Ctrl+");
        }

        if (Alt)
        {
            builder.Append("Alt+");
        }

        if (Shift)
        {
            builder.Append("Shift+");
        }

        if (Windows)
        {
            builder.Append("Win+");
        }

        builder.Append(NormalizeKeyName(Key));
        return builder.ToString();
    }

    public static HotkeyBinding DefaultOverlay() => new()
    {
        Control = true,
        Alt = true,
        Key = Key.O
    };

    public static HotkeyBinding DefaultSettings() => new()
    {
        Control = true,
        Alt = true,
        Key = Key.S
    };

    public static bool TryParse(string? text, out HotkeyBinding binding)
    {
        binding = new HotkeyBinding();

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var rawPart in parts)
        {
            var part = rawPart.Trim();
            switch (part.ToUpperInvariant())
            {
                case "CTRL":
                case "CONTROL":
                    binding.Control = true;
                    continue;
                case "ALT":
                    binding.Alt = true;
                    continue;
                case "SHIFT":
                    binding.Shift = true;
                    continue;
                case "WIN":
                case "WINDOWS":
                    binding.Windows = true;
                    continue;
            }

            if (!TryParseKey(part, out var key))
            {
                return false;
            }

            binding.Key = key;
        }

        return binding.Key != Key.None;
    }

    private static bool TryParseKey(string token, out Key key)
    {
        key = Key.None;
        var normalized = token.Trim();

        if (normalized.Length == 1 && char.IsLetter(normalized[0]))
        {
            normalized = normalized.ToUpperInvariant();
        }
        else if (normalized.Length == 1 && char.IsDigit(normalized[0]))
        {
            normalized = $"D{normalized}";
        }

        return Enum.TryParse(normalized, true, out key);
    }

    private static string NormalizeKeyName(Key key)
    {
        if (key is >= Key.D0 and <= Key.D9)
        {
            return ((char)('0' + (key - Key.D0))).ToString();
        }

        return key.ToString().ToUpperInvariant();
    }
}
