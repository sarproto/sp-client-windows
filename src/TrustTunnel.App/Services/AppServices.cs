using TrustTunnel.AppLogic;
using TrustTunnel.Core.Platform;
using TrustTunnel.Core.State;
using TrustTunnel.Core.Utils;
using TrustTunnel.Desktop;
using TrustTunnel.Platform.Windows;
using TrustTunnel.Presentation.Services;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Services;

/// <summary>
/// Composition root for the Windows WPF host. This is the only place that knows which concrete
/// platform adapters and VPN backend are used; other UI heads assemble the same portable services.
/// </summary>
public static class AppServices
{
    public static AppPaths Paths { get; private set; } = null!;
    public static AppState State { get; private set; } = null!;
    public static ConnectionController Connection { get; private set; } = null!;
    public static DialogService Dialogs { get; private set; } = null!;
    public static MainViewModel Main { get; private set; } = null!;
    public static PresentationServices Presentation { get; private set; } = null!;
    public static IPrivilegeService Privileges { get; private set; } = null!;
    public static IUrlProtocolService Protocol { get; private set; } = null!;
    public static IStartupService Startup { get; private set; } = null!;
    public static ISystemProxy SystemProxy { get; private set; } = null!;
    public static TrayService? Tray { get; set; }

    public static void Initialize()
    {
        // TRUSTTUNNELUI_HOME lets portable/automation runs redirect all user data (settings, profiles,
        // logs) to a disposable directory without touching the real %LocalAppData%\TrustTunnelUI.
        var rootOverride = Environment.GetEnvironmentVariable("TRUSTTUNNELUI_HOME");
        var root = !string.IsNullOrWhiteSpace(rootOverride)
            ? rootOverride
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrustTunnelUI");
        var bundledEngineDirectory = Path.Combine(AppContext.BaseDirectory, "engine");
        Paths = new AppPaths(root, bundledEngineDirectory);
        Paths.EnsureRoot();
        AppLog.Configure(Paths);

        var secrets = new DpapiSecretProtector();
        State = new AppState(Paths, secrets);

        Privileges = new WindowsPrivilegeService();
        Startup = new WindowsStartupService(Privileges);
        Protocol = new WindowsProtocolService(Privileges);
        SystemProxy = new WindowsSystemProxy();

        var enginePlatform = new WindowsEnginePlatform();
        var engineManager = new ProcessEngineManager(Paths, enginePlatform);
        var backend = new DesktopVpnBackend(
            Paths,
            engineManager,
            enginePlatform,
            new WindowsProcessResolver(),
            new WindowsTrafficMeter(),
            Privileges);
        var dispatcher = new WpfUiDispatcher();
        var networkProbe = new NetworkProbe();
        Connection = new ConnectionController(State, backend, Paths, SystemProxy, Privileges, networkProbe, dispatcher);

        var clipboard = new WpfClipboardService();
        Dialogs = new DialogService(clipboard);
        Presentation = new PresentationServices
        {
            State = State,
            Connection = Connection,
            Paths = Paths,
            Privileges = Privileges,
            NetworkProbe = networkProbe,
            EngineManager = engineManager,
            Startup = Startup,
            ProtocolRegistration = Protocol,
            Dispatcher = dispatcher,
            Dialogs = Dialogs,
            Clipboard = clipboard,
            Shell = new WpfShellLauncher(),
            Theme = new WpfThemeService(),
            Lifecycle = new WpfAppLifecycle(),
        };
        Main = new MainViewModel(Presentation);
    }
}
