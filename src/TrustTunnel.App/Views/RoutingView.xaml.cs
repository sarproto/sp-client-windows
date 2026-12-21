using System.Windows;
using System.Windows.Controls;

namespace TrustTunnel.App.Views;

public partial class RoutingView : UserControl
{
    public RoutingView() => InitializeComponent();

    private void RuleMenu_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { ContextMenu: { } menu } button) return;
        menu.DataContext = button.DataContext;
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }
}
