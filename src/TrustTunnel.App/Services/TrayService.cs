using System.Drawing;
using System.Windows;
using TrustTunnel.App;
using WinForms = System.Windows.Forms;

namespace TrustTunnel.App.Services;

/// <summary>System tray icon with quick actions.</summary>
public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ContextMenuStrip _menu;
    private readonly MainWindow _window;
    private bool _closeHintShown;
    private Core.Models.ConnectionState _lastState = Core.Models.ConnectionState.Disconnected;

    public TrayService(MainWindow window)
    {
        _window = window;
        _menu = new WinForms.ContextMenuStrip();
        _menu.Opening += (_, _) => RebuildMenu();
        _notifyIcon = new WinForms.NotifyIcon
        {
            Text = "TrustTunnel UI",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        try
        {
            _notifyIcon.Icon = Icon.ExtractAssociatedIcon(AppServices.Privileges.ExecutablePath)
                               ?? SystemIcons.Application;
        }
        catch
        {
            _notifyIcon.Icon = SystemIcons.Application;
        }
        _notifyIcon.DoubleClick += (_, _) => ShowWindow();
        RebuildMenu();

        AppServices.Connection.StatusChanged += status => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            UpdateTooltip();
            if (status.State == _lastState) return;
            _lastState = status.State;
            if (status.State == Core.Models.ConnectionState.Connected)
                ShowNotification("Connected", $"{status.ProfileName} · {(status.Mode == Core.Models.ConnectionMode.Tun ? "TUN" : "Proxy")}");
            else if (status.State == Core.Models.ConnectionState.Error)
                ShowNotification("Connection lost", status.Error ?? "Failed to connect");
        });
        AppServices.State.Profiles.CollectionChanged += (_, _) => Application.Current?.Dispatcher.BeginInvoke(RebuildMenu);
        UpdateTooltip();
    }

    public void ShowWindow()
    {
        _window.ShowFromTray();
        _window.Activate();
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();
        var show = new WinForms.ToolStripMenuItem("Open TrustTunnel UI");
        show.Font = new Font(show.Font, System.Drawing.FontStyle.Bold);
        show.Click += (_, _) => ShowWindow();
        _menu.Items.Add(show);
        _menu.Items.Add(new WinForms.ToolStripSeparator());

        var status = AppServices.Connection.GetStatus();
        var toggle = new WinForms.ToolStripMenuItem(
            status.State == Core.Models.ConnectionState.Connected ? "Disconnect" : "Connect");
        toggle.Click += async (_, _) =>
        {
            if (AppServices.Connection.State == Core.Models.ConnectionState.Connected)
                await AppServices.Connection.DisconnectAsync();
            else if (AppServices.Main.Dashboard.CurrentProfile != null)
                await AppServices.Main.Dashboard.ConnectProfileAsync(AppServices.Main.Dashboard.CurrentProfile);
            else
                ShowWindow();
        };
        _menu.Items.Add(toggle);

        var servers = new WinForms.ToolStripMenuItem("Server");
        foreach (var profile in AppServices.State.Profiles)
        {
            var item = new WinForms.ToolStripMenuItem(profile.Name)
            {
                Checked = profile.Id == (AppServices.Connection.CurrentProfile?.Id ?? AppServices.State.SelectedProfile?.Id),
            };
            var captured = profile;
            item.Click += async (_, _) =>
            {
                AppServices.State.SelectProfile(captured);
                AppServices.Main.Dashboard.NotifyProfileChanged();
                await AppServices.Main.Dashboard.ConnectProfileAsync(captured);
            };
            servers.DropDownItems.Add(item);
        }
        if (servers.DropDownItems.Count == 0)
            servers.DropDownItems.Add(new WinForms.ToolStripMenuItem("No servers") { Enabled = false });
        _menu.Items.Add(servers);

        _menu.Items.Add(new WinForms.ToolStripSeparator());
        var routing = new WinForms.ToolStripMenuItem("Routing");
        routing.Click += (_, _) =>
        {
            AppServices.Main.Navigate("routing");
            ShowWindow();
        };
        _menu.Items.Add(routing);
        var logs = new WinForms.ToolStripMenuItem("Logs");
        logs.Click += (_, _) =>
        {
            AppServices.Main.Navigate("logs");
            ShowWindow();
        };
        _menu.Items.Add(logs);

        _menu.Items.Add(new WinForms.ToolStripSeparator());
        var exit = new WinForms.ToolStripMenuItem("Exit");
        exit.Click += async (_, _) => await App.RequestExitAsync();
        _menu.Items.Add(exit);
    }

    public void UpdateTooltip()
    {
        var status = AppServices.Connection.GetStatus();
        var text = status.State switch
        {
            Core.Models.ConnectionState.Connected => $"TrustTunnel · connected · {status.ProfileName}",
            Core.Models.ConnectionState.Connecting => "TrustTunnel · connecting…",
            Core.Models.ConnectionState.Reconnecting => "TrustTunnel · reconnecting…",
            Core.Models.ConnectionState.Error => "TrustTunnel · error",
            _ => "TrustTunnel UI · not connected",
        };
        try { _notifyIcon.Text = text.Length > 63 ? text[..63] : text; } catch { /* ignore */ }
    }

    public void ShowNotification(string title, string message)
    {
        if (!AppServices.State.Settings.ShowNotifications) return;
        try
        {
            _notifyIcon.BalloonTipTitle = title;
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.ShowBalloonTip(3500);
        }
        catch { /* ignore */ }
    }

    public void ShowCloseHint()
    {
        if (_closeHintShown) return;
        _closeHintShown = true;
        ShowNotification("TrustTunnel UI", "The application is minimized to the tray and keeps running.");
    }

    public void Dispose()
    {
        try
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
        }
        catch { /* ignore */ }
    }
}
