using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TrustTunnel.App.Services;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += (_, _) => SyncTheme();
        AppServices.Main.Settings.PropertyChanged += OnSettingsChanged;
        Unloaded += (_, _) => AppServices.Main.Settings.PropertyChanged -= OnSettingsChanged;
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ThemeIndex))
            Dispatcher.BeginInvoke(SyncTheme);
    }

    private void SyncTheme() => Orb.IsLightTheme = !MainWindow.IsCurrentlyDark();

    private void Orb_MouseEnter(object sender, MouseEventArgs e) => UpdatePointer(e);

    private void Orb_MouseLeave(object sender, MouseEventArgs e)
    {
        Orb.IsHovered = false;
        Orb.IsPressed = false;
        Orb.PointerOffsetX = 0;
        Orb.PointerOffsetY = 0;
    }

    private void Orb_MouseMove(object sender, MouseEventArgs e) => UpdatePointer(e);

    private void UpdatePointer(MouseEventArgs e)
    {
        var pos = e.GetPosition(OrbHitArea);
        var dx = pos.X - OrbHitArea.ActualWidth * 0.5;
        var dy = pos.Y - OrbHitArea.ActualHeight * 0.5;
        Orb.PointerOffsetX = dx;
        Orb.PointerOffsetY = dy;
        var insideSphere = (dx * dx + dy * dy) <= 74.0 * 74.0;
        Orb.IsHovered = insideSphere;
        OrbHitArea.Cursor = insideSphere ? Cursors.Hand : Cursors.Arrow;
    }

    private void Orb_MouseDown(object sender, MouseButtonEventArgs e)
    {
        UpdatePointer(e);
        if (Orb.IsHovered) Orb.IsPressed = true;
    }

    private void Orb_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!Orb.IsPressed) return;
        Orb.IsPressed = false;

        if (DataContext is not DashboardViewModel vm) return;
        if (!vm.HasProfile)
        {
            vm.OpenServersCommand.Execute(null);
            return;
        }
        if (vm.ToggleConnectionCommand.CanExecute(null))
            vm.ToggleConnectionCommand.Execute(null);
    }

    private void PasteLink_Click(object sender, RoutedEventArgs e) =>
        AppServices.Main.Servers.ImportClipboardCommand.Execute(null);
}
