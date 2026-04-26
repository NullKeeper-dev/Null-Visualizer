using System.Windows.Media;
using NullVisualizer.App.Models;
using MediaColor = System.Windows.Media.Color;

namespace NullVisualizer.App.Services;

public static class ColorPresetCatalog
{
    public static void ApplyPreset(OverlaySettings overlaySettings, ColorBlindPreset preset)
    {
        overlaySettings.ColorPreset = preset;

        (overlaySettings.PrimaryColor, overlaySettings.SecondaryColor) = preset switch
        {
            ColorBlindPreset.Deuteranopia => (MediaColor.FromRgb(0x00, 0xB8, 0xC9), MediaColor.FromRgb(0xFF, 0xC8, 0x57)),
            ColorBlindPreset.Protanopia => (MediaColor.FromRgb(0x00, 0xC2, 0xFF), MediaColor.FromRgb(0xF4, 0xC4, 0x30)),
            ColorBlindPreset.HighContrast => (MediaColor.FromRgb(0xFF, 0xF2, 0x00), MediaColor.FromRgb(0xFF, 0x4F, 0x00)),
            _ => (MediaColor.FromRgb(0x93, 0x49, 0xFF), MediaColor.FromRgb(0x52, 0xE3, 0xFF))
        };
    }
}
