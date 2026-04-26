using System.Windows.Input;
using System.Windows.Interop;
using NullVisualizer.App.Interop;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private readonly HwndSource _source;
    private readonly Dictionary<int, HotkeyAction> _registeredActions = new();

    public GlobalHotkeyService()
    {
        var parameters = new HwndSourceParameters("NullVisualizerHotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0x800000
        };

        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public event EventHandler<HotkeyAction>? HotkeyPressed;

    public void UpdateBindings(HotkeyBinding overlayBinding, HotkeyBinding settingsBinding)
    {
        UnregisterAll();
        Register(HotkeyAction.ToggleOverlay, overlayBinding);
        Register(HotkeyAction.OpenSettings, settingsBinding);
    }

    private void Register(HotkeyAction action, HotkeyBinding binding)
    {
        if (binding.Key == Key.None)
        {
            return;
        }

        var modifiers = 0u;
        if (binding.Control)
        {
            modifiers |= NativeMethods.ModControl;
        }

        if (binding.Alt)
        {
            modifiers |= NativeMethods.ModAlt;
        }

        if (binding.Shift)
        {
            modifiers |= NativeMethods.ModShift;
        }

        if (binding.Windows)
        {
            modifiers |= NativeMethods.ModWin;
        }

        var id = (int)action;
        var virtualKey = (uint)KeyInterop.VirtualKeyFromKey(binding.Key);
        if (NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, virtualKey))
        {
            _registeredActions[id] = action;
        }
    }

    private void UnregisterAll()
    {
        foreach (var id in _registeredActions.Keys.ToList())
        {
            NativeMethods.UnregisterHotKey(_source.Handle, id);
        }

        _registeredActions.Clear();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WmHotKey)
        {
            var id = wParam.ToInt32();
            if (_registeredActions.TryGetValue(id, out var action))
            {
                HotkeyPressed?.Invoke(this, action);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.RemoveHook(WndProc);
        _source.Dispose();
    }
}
