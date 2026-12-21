using System.Windows;
using TrustTunnel.App.Services;

namespace TrustTunnel.App.Dialogs;

public partial class MessageDialog : Window
{
    public MessageDialog()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
    }

    public static bool Show(Window? owner, string title, string message, string primary = "OK",
        string? cancel = null, bool danger = false)
    {
        var dialog = new MessageDialog
        {
            Owner = owner ?? Application.Current.MainWindow,
        };
        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;
        dialog.PrimaryButton.Content = primary;
        dialog.PrimaryButton.Style = (Style)dialog.FindResource(danger ? "DangerButton" : "PrimaryButton");
        if (cancel == null)
        {
            dialog.CancelButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            dialog.CancelButton.Content = cancel;
        }
        if (danger)
        {
            dialog.IconBadge.Background = (Brush)dialog.FindResource("DangerSoft");
            dialog.IconText.Foreground = (Brush)dialog.FindResource("Danger");
            dialog.IconText.Text = "\uE7BA";
        }
        return dialog.ShowDialog() == true;
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

public static class WindowTheme
{
    public static void Apply(Window window)
    {
        try
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            ThemeManager.ApplyToHandle(handle);
        }
        catch { /* ignore */ }
    }
}
