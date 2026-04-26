# Null Visualizer

Null Visualizer is a Windows desktop accessibility overlay for FPS players with hearing loss, deafness, or auditory processing disorder. It captures system playback with WASAPI loopback, estimates directional energy in real time, and renders a transparent sci-fi HUD overlay above the game without reading memory, injecting DLLs, or touching anti-cheat boundaries.

## What’s Included

- Tray-first WPF desktop app targeting `net8.0-windows`
- Transparent click-through overlay window with compass-ring HUD
- WASAPI loopback capture with FFT and per-channel RMS analysis via `NAudio`
- Direction mapping for stereo and common multichannel layouts
- Device selection, thresholding, band-pass controls, noise gate, and per-zone sensitivity
- Overlay appearance controls for placement, scale, colors, style, pulse, decay, and idle ring
- Global hotkeys, startup registration, JSON import/export, and named profiles
- Logo deliverables in `assets/logo/` plus runtime tray/app icon assets in `src/NullVisualizer.App/Assets/`
- Inno Setup installer script for user-level deployment

## Project Layout

- `src/NullVisualizer.App/` desktop application
- `assets/logo/` SVG master, PNG sizes, ICO files, prompt, and generation script
- `scripts/publish.ps1` release publish helper
- `installer/NullVisualizer.iss` Inno Setup installer

## Build

```powershell
dotnet build NullVisualizer.slnx
```

Smoke launch:

```powershell
Start-Process .\src\NullVisualizer.App\bin\Debug\net8.0-windows\NullVisualizer.App.exe
```

Release publish:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\publish.ps1
```

## Installer

1. Run the publish script above.
2. Open `installer/NullVisualizer.iss` in Inno Setup.
3. Build the installer with `ISCC` or the Inno Setup UI.

The installer is configured for:

- per-user install under `%LOCALAPPDATA%\NullVisualizer\`
- optional desktop shortcut
- Start Menu entry
- optional startup registry entry
- uninstaller cleanup without elevation

## Accessibility

- The settings UI is keyboard navigable and exposes accessible names on interactive controls.
- Color presets include `Default`, `Deuteranopia`, `Protanopia`, and `High Contrast`.
- The product description and packaging position the app explicitly as assistive technology.

## Current Limitations

- The current overlay implementation uses a layered click-through WPF window. It works well for normal desktop composition and most borderless/windowed games, but true exclusive-fullscreen compatibility is not guaranteed in every title.
- Direction estimation from stereo output is heuristic. Native multichannel output yields better rear/side separation than stereo-only mixes.
- Height/elevation indicators are only lit when extra channels are present in the playback mix.
