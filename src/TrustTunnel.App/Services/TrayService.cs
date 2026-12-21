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
                ShowNotification("Подключено", $"{status.ProfileName} · {(status.Mode == Core.Models.ConnectionMode.Tun ? "TUN" : "Proxy")}");
            else if (status.State == Core.Models.ConnectionState.Error)
                ShowNotification("Соединение потеряно", status.Error ?? "Не удалось подключиться");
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
        var show = new WinForms.ToolStripMenuItem("Открыть TrustTunnel UI");
        show.Font = new Font(show.Font, System.Drawing.FontStyle.Bold);
        show.Click += (_, _) => ShowWindow();
        _menu.Items.Add(show);
        _menu.Items.Add(new WinForms.ToolStripSeparator());

        var status = AppServices.Connection.GetStatus();
        var toggle = new WinForms.ToolStripMenuItem(
            status.State == Core.Models.ConnectionState.Connected ? "Отключить" : "Подключить");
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

        var servers = new WinForms.ToolStripMenuItem("Сервер");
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
            servers.DropDownItems.Add(new WinForms.ToolStripMenuItem("Нет серверов") { Enabled = false });
        _menu.Items.Add(servers);

        _menu.Items.Add(new WinForms.ToolStripSeparator());
        var routing = new WinForms.ToolStripMenuItem("Маршрутизация");
        routing.Click += (_, _) =>
        {
            AppServices.Main.Navigate("routing");
            ShowWindow();
        };
        _menu.Items.Add(routing);
        var logs = new WinForms.ToolStripMenuItem("Журнал");
        logs.Click += (_, _) =>
        {
            AppServices.Main.Navigate("logs");
            ShowWindow();
        };
        _menu.Items.Add(logs);

        _menu.Items.Add(new WinForms.ToolStripSeparator());
        var exit = new WinForms.ToolStripMenuItem("Выход");
        exit.Click += async (_, _) => await App.RequestExitAsync();
        _menu.Items.Add(exit);
    }

    public void UpdateTooltip()
    {
        var status = AppServices.Connection.GetStatus();
        var text = status.State switch
        {
            Core.Models.ConnectionState.Connected => $"TrustTunnel · подключено · {status.ProfileName}",
            Core.Models.ConnectionState.Connecting => "TrustTunnel · подключение…",
            Core.Models.ConnectionState.Reconnecting => "TrustTunnel · переподключение…",
            Core.Models.ConnectionState.Error => "TrustTunnel · ошибка",
            _ => "TrustTunnel UI · не подключено",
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
        ShowNotification("TrustTunnel UI", "Приложение свёрнуто в трей и продолжает работать.");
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
