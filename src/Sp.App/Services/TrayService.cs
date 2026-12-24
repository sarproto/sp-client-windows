using System.Collections.Specialized;
using System.Drawing;
using System.Windows;
using Sp.App;
using Sp.Core.Models;
using WinForms = System.Windows.Forms;

namespace Sp.App.Services;

/// <summary>System tray icon with quick actions.</summary>
public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _notifyIcon;
    private readonly WinForms.ContextMenuStrip _menu;
    private readonly MainWindow _window;
    private readonly Action<ConnectionStatus> _statusHandler;
    private readonly NotifyCollectionChangedEventHandler _profilesHandler;
    private readonly Icon? _extractedIcon;
    private Font? _boldFont;
    private bool _closeHintShown;
    private bool _disposed;
    private ConnectionState _lastState = ConnectionState.Disconnected;

    public TrayService(MainWindow window)
    {
        _window = window;
        _menu = new WinForms.ContextMenuStrip();
        _menu.Opening += (_, _) => RebuildMenu();
        _notifyIcon = new WinForms.NotifyIcon
        {
            Text = "SarProto",
            Visible = true,
            ContextMenuStrip = _menu,
        };
        try
        {
            _extractedIcon = Icon.ExtractAssociatedIcon(AppServices.Privileges.ExecutablePath);
            _notifyIcon.Icon = _extractedIcon ?? SystemIcons.Application;
        }
        catch
        {
            _notifyIcon.Icon = SystemIcons.Application;
        }
        _notifyIcon.DoubleClick += (_, _) => ShowWindow();

        _statusHandler = status => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (_disposed) return;
            UpdateTooltip();
            if (status.State == _lastState) return;
            _lastState = status.State;
            if (status.State == ConnectionState.Connected)
                ShowNotification("Connected", $"{status.ProfileName} · {(status.Mode == ConnectionMode.Tun ? "TUN" : "Proxy")}");
            else if (status.State == ConnectionState.Error)
                ShowNotification("Connection lost", status.Error ?? "Failed to connect");
        });
        _profilesHandler = (_, _) => Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            if (!_disposed) RebuildMenu();
        });

        AppServices.Connection.StatusChanged += _statusHandler;
        AppServices.State.Profiles.CollectionChanged += _profilesHandler;
        RebuildMenu();
        UpdateTooltip();
    }

    public void ShowWindow()
    {
        _window.ShowFromTray();
        _window.Activate();
    }

    private void ClearMenuItems()
    {
        foreach (WinForms.ToolStripItem item in _menu.Items)
            item.Dispose();
        _menu.Items.Clear();
        _boldFont?.Dispose();
        _boldFont = null;
    }

    private void RebuildMenu()
    {
        ClearMenuItems();
        var show = new WinForms.ToolStripMenuItem("Open SarProto");
        _boldFont = new Font(show.Font, System.Drawing.FontStyle.Bold);
        show.Font = _boldFont;
        show.Click += (_, _) => ShowWindow();
        _menu.Items.Add(show);
        _menu.Items.Add(new WinForms.ToolStripSeparator());

        var status = AppServices.Connection.GetStatus();
        var isBusy = status.State is ConnectionState.Connecting or ConnectionState.Reconnecting or ConnectionState.Disconnecting;
        var toggleLabel = status.State == ConnectionState.Connected
            ? "Disconnect"
            : isBusy
                ? "Cancel"
                : "Connect";
        var toggle = new WinForms.ToolStripMenuItem(toggleLabel);
        toggle.Click += async (_, _) =>
        {
            var cur = AppServices.Connection.State;
            if (cur is ConnectionState.Connected or ConnectionState.Connecting or ConnectionState.Reconnecting or ConnectionState.Disconnecting)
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
            ConnectionState.Connected => $"SarProto · connected · {status.ProfileName}",
            ConnectionState.Connecting => "SarProto · connecting…",
            ConnectionState.Reconnecting => "SarProto · reconnecting…",
            ConnectionState.Disconnecting => "SarProto · disconnecting…",
            ConnectionState.Error => "SarProto · error",
            _ => "SarProto · not connected",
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
        ShowNotification("SarProto", "The application is minimized to the tray and keeps running.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            AppServices.Connection.StatusChanged -= _statusHandler;
            AppServices.State.Profiles.CollectionChanged -= _profilesHandler;
            _notifyIcon.Visible = false;
            ClearMenuItems();
            _notifyIcon.Dispose();
            _menu.Dispose();
            _extractedIcon?.Dispose();
        }
        catch { /* ignore */ }
    }
}
