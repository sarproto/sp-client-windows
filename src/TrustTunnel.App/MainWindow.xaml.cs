using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TrustTunnel.App.Services;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App;

public partial class MainWindow : Window
{
    private bool _forceClose;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = AppServices.Main;
        Width = Math.Max(MinWidth, AppServices.State.Settings.WindowWidth);
        Height = Math.Max(MinHeight, AppServices.State.Settings.WindowHeight);
        SourceInitialized += OnSourceInitialized;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        AppServices.Main.PropertyChanged += OnMainPropertyChanged;
        Closed += (_, _) => AppServices.Main.PropertyChanged -= OnMainPropertyChanged;
        Loaded += (_, _) =>
        {
            AnimateEntrance();
            if (AppServices.State.Settings.StartMinimized && Environment.GetCommandLineArgs()
                    .Any(arg => arg is "--autostart" or "--minimized"))
                HideToTray();
        };
    }

    private void OnMainPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.CurrentPage)) return;
        Dispatcher.BeginInvoke(new Action(AnimatePage), DispatcherPriority.Background);
    }

    private void AnimateEntrance()
    {
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        WindowBorder.BeginAnimation(OpacityProperty, fade);
    }

    private void AnimatePage()
    {
        if (!IsLoaded) return;
        PageHost.BeginAnimation(OpacityProperty, null);
        PageHost.Opacity = 0;
        PageShift.BeginAnimation(TranslateTransform.YProperty, null);
        PageShift.Y = 12;
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        var slide = new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(300))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        PageHost.BeginAnimation(OpacityProperty, fade);
        PageShift.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private void Status_Click(object sender, RoutedEventArgs e) => AppServices.Main.Navigate("dashboard");

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        ShowInTaskbar = true;
        Activate();
        Topmost = true;
        Topmost = false;
        Focus();
    }

    public void HideToTray()
    {
        ShowInTaskbar = false;
        Hide();
    }

    public void ForceClose()
    {
        _forceClose = true;
        Close();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var dark = AppServices.State.Settings.Theme == Core.Models.AppTheme.Dark ||
                       (AppServices.State.Settings.Theme == Core.Models.AppTheme.System && ThemeManager.IsSystemDark());
            var value = dark ? 1 : 0;
            DwmSetWindowAttribute(handle, 20, ref value, Marshal.SizeOf<int>());
            var corner = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(handle, 33, ref corner, Marshal.SizeOf<int>());
        }
        catch { /* ignore */ }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        MaximizeButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        if (WindowState == WindowState.Minimized && AppServices.State.Settings.MinimizeToTray)
            HideToTray();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_forceClose || App.Exiting || !AppServices.State.Settings.CloseToTray)
        {
            AppServices.State.Settings.WindowWidth = ActualWidth;
            AppServices.State.Settings.WindowHeight = ActualHeight;
            AppServices.State.SaveSettings();
            return;
        }
        e.Cancel = true;
        HideToTray();
        AppServices.Tray?.ShowCloseHint();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
