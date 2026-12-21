using System.Windows;
using System.Windows.Controls;

namespace TrustTunnel.App.Views;

public partial class ServersView : UserControl
{
    public ServersView() => InitializeComponent();

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        AddPopup.IsOpen = true;
        AddPopup.PlacementTarget = (UIElement)sender;
    }

    private void CloseAddPopup(object sender, RoutedEventArgs e) => AddPopup.IsOpen = false;

    private void ServerMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { ContextMenu: { } menu } button) return;
        menu.DataContext = button.DataContext;
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }

    private void ServerRow_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (IsInsideButton(e.OriginalSource as DependencyObject)) return;
        if (sender is not FrameworkElement { DataContext: TrustTunnel.Presentation.ViewModels.ProfileItem item }) return;
        if (DataContext is TrustTunnel.Presentation.ViewModels.ServersViewModel viewModel) viewModel.Select(item);
    }

    private static bool IsInsideButton(DependencyObject? element)
    {
        while (element != null)
        {
            if (element is Button) return true;
            element = System.Windows.Media.VisualTreeHelper.GetParent(element);
        }
        return false;
    }
}
