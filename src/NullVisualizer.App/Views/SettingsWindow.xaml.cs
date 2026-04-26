using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using NullVisualizer.App.Models;
using NullVisualizer.App.Services;
using NullVisualizer.App.ViewModels;
using MessageBox = System.Windows.MessageBox;
using MediaColor = System.Windows.Media.Color;

namespace NullVisualizer.App.Views;

public partial class SettingsWindow : Window
{
    private const string DocumentationUrl = "https://github.com/oNullr/Null-Visualizer";

    public SettingsWindow(SettingsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => UpdatePlacementMarker();
    }

    public event EventHandler<AppSettings>? SaveRequested;

    public event EventHandler<string>? SaveProfileRequested;

    public event EventHandler<string>? LoadProfileRequested;

    public event EventHandler<string>? DeleteProfileRequested;

    public event EventHandler? ExportRequested;

    public event EventHandler? ImportRequested;

    public event EventHandler<string>? LinkRequested;

    private SettingsViewModel ViewModel => (SettingsViewModel)DataContext;

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.TryApplyHotkeys(out var errorMessage))
        {
            MessageBox.Show(errorMessage, "Null Visualizer", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SaveRequested?.Invoke(this, ViewModel.Settings);
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void SaveProfileButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ViewModel.ProfileDraftName))
        {
            MessageBox.Show("Provide a profile name first.", "Null Visualizer", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        SaveProfileRequested?.Invoke(this, ViewModel.ProfileDraftName.Trim());
    }

    private void LoadProfileButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(ViewModel.SelectedProfile))
        {
            LoadProfileRequested?.Invoke(this, ViewModel.SelectedProfile);
        }
    }

    private void DeleteProfileButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(ViewModel.SelectedProfile))
        {
            DeleteProfileRequested?.Invoke(this, ViewModel.SelectedProfile);
        }
    }

    private void ExportButton_OnClick(object sender, RoutedEventArgs e)
    {
        ExportRequested?.Invoke(this, EventArgs.Empty);
    }

    private void ImportButton_OnClick(object sender, RoutedEventArgs e)
    {
        ImportRequested?.Invoke(this, EventArgs.Empty);
    }

    private void DocumentationButton_OnClick(object sender, RoutedEventArgs e)
    {
        LinkRequested?.Invoke(this, DocumentationUrl);
    }

    private void PrimaryColorButton_OnClick(object sender, RoutedEventArgs e)
    {
        ChooseColor(color => ViewModel.Settings.Overlay.PrimaryColor = color);
    }

    private void SecondaryColorButton_OnClick(object sender, RoutedEventArgs e)
    {
        ChooseColor(color => ViewModel.Settings.Overlay.SecondaryColor = color);
    }

    private void ColorPresetComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ColorPresetCatalog.ApplyPreset(ViewModel.Settings.Overlay, ViewModel.Settings.Overlay.ColorPreset);
    }

    private void ChooseColor(Action<MediaColor> setter)
    {
        using var dialog = new ColorDialog
        {
            FullOpen = true,
            AllowFullOpen = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            setter(MediaColor.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B));
        }
    }

    private void PlacementCanvas_OnMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not Canvas canvas)
        {
            return;
        }

        var point = e.GetPosition(canvas);
        var normalizedX = Math.Clamp(point.X / canvas.ActualWidth, 0.05, 0.95);
        var normalizedY = Math.Clamp(point.Y / canvas.ActualHeight, 0.05, 0.95);

        ViewModel.Settings.Overlay.PositionX = normalizedX;
        ViewModel.Settings.Overlay.PositionY = normalizedY;
        UpdatePlacementMarker();
    }

    private void PlacementCanvas_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdatePlacementMarker();
    }

    private void UpdatePlacementMarker()
    {
        if (!IsLoaded || PlacementCanvas.ActualWidth <= 0 || PlacementCanvas.ActualHeight <= 0)
        {
            return;
        }

        var x = ViewModel.Settings.Overlay.PositionX * PlacementCanvas.ActualWidth;
        var y = ViewModel.Settings.Overlay.PositionY * PlacementCanvas.ActualHeight;

        Canvas.SetLeft(PlacementMarker, x - (PlacementMarker.Width / 2));
        Canvas.SetTop(PlacementMarker, y - (PlacementMarker.Height / 2));
    }
}
