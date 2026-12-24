using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;
using Saturn.App.Dialogs;
using Saturn.App.Services;
using Saturn.Core.Models;
using Saturn.Core.Toml;
using Saturn.Core.Utils;
using Saturn.Presentation.ViewModels;

namespace Saturn.App;

public partial class App : Application
{
    public static bool Exiting { get; private set; }

    private static Mutex? _mutex;
    private static string _pipeName = "Saturn";
    private static CancellationTokenSource? _pipeCts;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        System.Windows.Media.Animation.Timeline.DesiredFrameRateProperty.OverrideMetadata(
            typeof(System.Windows.Media.Animation.Timeline),
            new FrameworkPropertyMetadata { DefaultValue = 120 });
        AppServices.Initialize();
        var settings = AppServices.State.Settings;
        AppLog.MinimumLevel = settings.LogLevel switch
        {
            "error" => LogLevel.Error,
            "warn" => LogLevel.Warn,
            "debug" => LogLevel.Debug,
            "trace" => LogLevel.Trace,
            _ => LogLevel.Info,
        };
        AppLog.Start();

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            AppLog.Error("app", "Unhandled task exception", args.Exception);
            args.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                AppLog.Error("app", "Fatal error", ex);
        };

        ThemeManager.Apply(settings.Theme);

        var userName = Environment.UserName;
        // SATURN_INSTANCE isolates automation/secondary profiles from the normal single-instance mutex.
        var instanceSuffix = Environment.GetEnvironmentVariable("SATURN_INSTANCE");
        var instanceId = string.IsNullOrWhiteSpace(instanceSuffix) ? userName : userName + "." + instanceSuffix.Trim();
        _pipeName = "Saturn." + instanceId;
        var mutexName = @"Local\Saturn." + instanceId;
        _mutex = new Mutex(false, mutexName);
        var waitMs = e.Args.Contains("--elevated", StringComparer.OrdinalIgnoreCase) ? 8000 : 0;
        bool isFirst;
        try
        {
            isFirst = _mutex.WaitOne(waitMs);
        }
        catch (AbandonedMutexException)
        {
            isFirst = true;
        }

        if (!isFirst)
        {
            SendToRunningInstance(e.Args);
            Shutdown(0);
            return;
        }

        AppServices.Connection.RecoverStaleSession();
        try
        {
            if (settings.RegisterTtProtocol) AppServices.Protocol.Register();
            else AppServices.Protocol.Unregister();
        }
        catch (Exception ex)
        {
            AppLog.Debug("app", "Failed to register saturn://: " + ex.Message);
        }

        var window = new MainWindow();
        MainWindow = window;
        AppServices.Tray = new TrayService(window);
        window.Show();

        StartPipeServer();

        var hide = ShouldStartHidden(e.Args);
        if (hide) window.HideToTray();

        _ = Dispatcher.BeginInvoke(new Action(async () => await HandleStartupAsync(e.Args)),
            DispatcherPriority.ApplicationIdle);
    }

    private static bool ShouldStartHidden(string[] args)
    {
        var settings = AppServices.State.Settings;
        var minimized = args.Contains("--minimized", StringComparer.OrdinalIgnoreCase);
        var autostart = args.Contains("--autostart", StringComparer.OrdinalIgnoreCase);
        var hasImport = FindArg(args, "--import") != null;
        var hasConnect = FindArg(args, "--connect-profile") != null;
        if (hasImport || hasConnect) return false;
        return settings.StartMinimized && (minimized || autostart);
    }

    private async Task HandleStartupAsync(string[] args)
    {
        try
        {
            await AppServices.Main.InitializeAsync();

            var page = FindArg(args, "--page");
            if (!string.IsNullOrWhiteSpace(page)) AppServices.Main.Navigate(page);

            var dialogName = FindArg(args, "--dialog");
            var screenshot = FindArg(args, "--screenshot");
            if (!string.IsNullOrWhiteSpace(dialogName))
            {
                await Task.Delay(400);
                var dialog = CreatePreviewDialog(dialogName);
                if (dialog != null)
                {
                    dialog.Owner = MainWindow;
                    dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    dialog.Show();
                    await Task.Delay(600);
                    if (!string.IsNullOrWhiteSpace(screenshot) && dialog.Content is FrameworkElement element)
                        CaptureVisual(element, screenshot);
                    dialog.Close();
                }
                Shutdown();
                return;
            }

            if (!string.IsNullOrWhiteSpace(screenshot) && string.IsNullOrWhiteSpace(FindArg(args, "--connect-profile")))
            {
                await Task.Delay(1200);
                if (args.Contains("--expand-all", StringComparer.OrdinalIgnoreCase))
                {
                    if (MainWindow?.Content is FrameworkElement content) ExpandAll(content);
                    await Task.Delay(400);
                }
                if (args.Contains("--scroll-bottom", StringComparer.OrdinalIgnoreCase))
                {
                    if (MainWindow?.Content is FrameworkElement content) ScrollToBottom(content);
                    await Task.Delay(400);
                }
                CaptureWindow(screenshot);
                Shutdown();
                return;
            }

            var import = FindArg(args, "--import");
            if (!string.IsNullOrWhiteSpace(import))
            {
                var text = import;
                if (File.Exists(import)) text = File.ReadAllText(import);
                var result = AppServices.Dialogs.ImportConfig(text);
                if (result != null) await AppServices.Main.Servers.ApplyImportAsync(result);
            }

            var modeArg = FindArg(args, "--mode");
            if (string.Equals(modeArg, "tun", StringComparison.OrdinalIgnoreCase))
            {
                AppServices.State.Settings.Mode = ConnectionMode.Tun;
                AppServices.State.SaveSettings();
            }

            var connect = FindArg(args, "--connect-profile");
            Profile? profile = null;
            if (Guid.TryParse(connect, out var id)) profile = AppServices.State.FindProfile(id);
            if (profile == null && AppServices.State.Settings.AutoConnect)
            {
                var autoId = AppServices.State.Settings.AutoConnectProfileId;
                profile = autoId != null
                    ? AppServices.State.FindProfile(autoId.Value)
                    : AppServices.State.SelectedProfile;
            }

            if (profile != null)
            {
                AppServices.State.SelectProfile(profile);
                AppServices.Main.Dashboard.NotifyProfileChanged();
                if (import == null) await AppServices.Main.Dashboard.ConnectProfileAsync(profile);
            }

            if (!string.IsNullOrWhiteSpace(screenshot))
            {
                var delayMs = int.TryParse(FindArg(args, "--screenshot-delay"), out var parsedDelay)
                    ? Math.Clamp(parsedDelay, 100, 30000)
                    : 1600;
                await Task.Delay(delayMs);
                CaptureWindow(screenshot);
                await RequestExitAsync();
                return;
            }

            var autoExit = FindArg(args, "--auto-exit");
            if (int.TryParse(autoExit, out var exitMs) && exitMs > 0)
            {
                _ = Task.Run(async () =>
                {
                    await Task.Delay(exitMs);
                    await Dispatcher.InvokeAsync(async () => await RequestExitAsync());
                });
            }

            _ = AppServices.Main.AutoRefreshSubscriptionsAsync();
        }
        catch (Exception ex)
        {
            AppLog.Error("app", "Startup error", ex);
        }
    }

    private static string? FindArg(string[] args, string name)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                return i + 1 < args.Length ? args[i + 1] : null;
            if (args[i].StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
                return args[i][(name.Length + 1)..];
        }
        return null;
    }

    private static void CaptureWindow(string path)
    {
        var window = Current.MainWindow;
        if (window?.Content is FrameworkElement content) CaptureVisual(content, path);
    }

    private static void ScrollToBottom(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is System.Windows.Controls.ScrollViewer scrollViewer)
            {
                scrollViewer.ScrollToEnd();
                return;
            }
            ScrollToBottom(child);
        }
    }

    private static void ExpandAll(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is System.Windows.Controls.Expander expander) expander.IsExpanded = true;
            ExpandAll(child);
        }
    }

    private static Window? CreatePreviewDialog(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "profile":
            {
                var profile = AppServices.State.SelectedProfile;
                return new ProfileEditorWindow(profile, "Server settings");
            }
            case "import":
            {
                var profile = AppServices.State.SelectedProfile;
                var text = profile == null ? "saturn://?" : Core.DeepLink.DeepLinkCodec.Encode(profile.Endpoint, profile.Name);
                return new ImportWindow(text, clipboard: AppServices.Presentation.Clipboard);
            }
            case "rule":
                return new RuleEditorWindow(new Core.Models.RoutingRule
                {
                    Target = Core.Models.RuleTargetType.DomainSuffix,
                    Value = "example.com, *.example.net",
                    Action = Core.Models.RuleAction.Proxy,
                    Name = "Sample rule",
                });
            case "message":
            {
                var dialog = new MessageDialog();
                dialog.TitleText.Text = "Failed to connect";
                dialog.MessageText.Text = "The server did not confirm the connection within 50 seconds. Check the address, username, password and certificate.";
                dialog.PrimaryButton.Content = "Got it";
                dialog.CancelButton.Visibility = Visibility.Collapsed;
                return dialog;
            }
            default:
                return null;
        }
    }

    private static void CaptureVisual(FrameworkElement visual, string path)
    {
        try
        {
            visual.UpdateLayout();
            var width = (int)Math.Ceiling(visual.ActualWidth);
            var height = (int)Math.Ceiling(visual.ActualHeight);
            if (width <= 0 || height <= 0) return;
            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(width, height, 96, 96,
                PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            using var stream = File.Create(path);
            encoder.Save(stream);
            AppLog.Info("app", "UI screenshot saved: " + path);
        }
        catch (Exception ex)
        {
            AppLog.Warn("app", "Failed to take a screenshot: " + ex.Message);
        }
    }

    private static void StartPipeServer()
    {
        _pipeCts = new CancellationTokenSource();
        var token = _pipeCts.Token;
        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var security = new PipeSecurity();
                    var userSid = System.Security.Principal.WindowsIdentity.GetCurrent().User;
                    if (userSid != null)
                        security.AddAccessRule(new PipeAccessRule(userSid, PipeAccessRights.ReadWrite,
                            System.Security.AccessControl.AccessControlType.Allow));
                    await using var server = NamedPipeServerStreamAcl.Create(_pipeName, PipeDirection.In, 1,
                        PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
                    await server.WaitForConnectionAsync(token).ConfigureAwait(false);
                    using var reader = new StreamReader(server, Encoding.UTF8);
                    var json = await reader.ReadToEndAsync(token).ConfigureAwait(false);
                    var args = JsonSerializer.Deserialize<string[]>(json) ?? [];
                    Current.Dispatcher.Invoke(() => HandleSecondInstance(args));
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    AppLog.Debug("app", "Second instance channel: " + ex.Message);
                    try { await Task.Delay(500, token).ConfigureAwait(false); } catch { break; }
                }
            }
        }, token);
    }

    private static void SendToRunningInstance(string[] args)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out,
                PipeOptions.CurrentUserOnly);
            client.Connect(2000);
            using var writer = new StreamWriter(client, new UTF8Encoding(false));
            writer.Write(JsonSerializer.Serialize(args));
            writer.Flush();
        }
        catch
        {
            // No running instance or a mismatched user: the new instance will exit silently.
        }
    }

    private static void HandleSecondInstance(string[] args)
    {
        var window = Current.MainWindow;
        if (window is MainWindow main) main.ShowFromTray();
        var import = FindArg(args, "--import");
        if (!string.IsNullOrWhiteSpace(import))
        {
            try
            {
                var text = import;
                if (File.Exists(import)) text = File.ReadAllText(import);
                var result = AppServices.Dialogs.ImportConfig(text);
                if (result != null) _ = AppServices.Main.Servers.ApplyImportAsync(result);
            }
            catch (Exception ex)
            {
                AppServices.Dialogs.Info("Import error", ex.Message);
            }
        }
        var connect = FindArg(args, "--connect-profile");
        if (Guid.TryParse(connect, out var id))
        {
            var profile = AppServices.State.FindProfile(id);
            if (profile != null) _ = AppServices.Main.Dashboard.ConnectProfileAsync(profile);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AppLog.Error("app", "Unhandled UI error: " + e.Exception);
        e.Handled = true;
        try
        {
            AppServices.Dialogs?.Info("Unexpected error", e.Exception.Message);
        }
        catch { /* ignore */ }
    }

    public static async Task RequestExitAsync()
    {
        if (Exiting) return;
        Exiting = true;
        try { await AppServices.Connection.DisconnectAsync(); } catch { /* ignore */ }
        try
        {
            AppServices.State.Settings.WindowWidth = Current.MainWindow?.ActualWidth ?? 1180;
            AppServices.State.Settings.WindowHeight = Current.MainWindow?.ActualHeight ?? 760;
            AppServices.State.SaveSettings();
            AppServices.State.SaveProfiles();
        }
        catch { /* ignore */ }
        AppServices.Tray?.Dispose();
        AppServices.Main?.Dispose();
        Current.Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Exiting = true;
        try { Task.Run(() => AppServices.Connection.DisconnectAsync()).Wait(TimeSpan.FromSeconds(3)); } catch { /* ignore */ }
        try { AppServices.Tray?.Dispose(); } catch { /* ignore */ }
        try { AppServices.Main?.Dispose(); } catch { /* ignore */ }
        try { _pipeCts?.Cancel(); } catch { /* ignore */ }
        try
        {
            if (_mutex != null)
            {
                _mutex.ReleaseMutex();
                _mutex.Dispose();
            }
        }
        catch { /* ignore */ }
        base.OnExit(e);
    }
}
