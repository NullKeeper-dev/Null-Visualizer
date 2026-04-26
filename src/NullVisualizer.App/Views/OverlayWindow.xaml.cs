using System.Windows;
using System.Windows.Interop;
using NullVisualizer.App.Interop;
using NullVisualizer.App.Models;

namespace NullVisualizer.App.Views;

public partial class OverlayWindow : Window
{
    public OverlayWindow(AppSettings settings)
    {
        InitializeComponent();
        ApplySettings(settings);
        SourceInitialized += OnSourceInitialized;
    }

    public void ApplySettings(AppSettings settings)
    {
        OverlayCanvas.ApplySettings(settings);
        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;
    }

    public void ApplySnapshot(AudioAnalysisSnapshot snapshot)
    {
        OverlayCanvas.ApplySnapshot(snapshot);
    }

    public void ShowOverlay()
    {
        if (!IsVisible)
        {
            Show();
        }

        Topmost = true;
    }

    public void HideOverlay()
    {
        Hide();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var extendedStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
        extendedStyle |= NativeMethods.WsExTransparent | NativeMethods.WsExLayered | NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate;
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GwlExStyle, new IntPtr(extendedStyle));
        NativeMethods.SetWindowPos(
            handle,
            NativeMethods.HwndTopMost,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNoMove | NativeMethods.SwpNoSize | NativeMethods.SwpNoActivate | NativeMethods.SwpShowWindow);
    }
}
