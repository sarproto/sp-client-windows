using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using TrustTunnel.App.Services;
using TrustTunnel.Core.Models;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App;

public partial class MainWindow : Window
{
    private static readonly string[] TabKeys = ["dashboard", "servers", "routing", "logs", "settings"];
    private bool _forceClose;
    private string _activeNavKey = "dashboard";

    public MainWindow()
    {
        InitializeComponent();
        DataContext = AppServices.Main;

        // Upgrade legacy wide desktop dimensions to portrait mobile-first defaults
        var savedW = AppServices.State.Settings.WindowWidth;
        var savedH = AppServices.State.Settings.WindowHeight;
        if (savedW >= 900 || savedW < MinWidth)
        {
            Width = 430;
            Height = 780;
        }
        else
        {
            Width = Math.Max(MinWidth, savedW);
            Height = Math.Max(MinHeight, savedH);
        }

        UpdateThemeGlyph();
        SyncDockState(animate: false);
        SourceInitialized += OnSourceInitialized;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
        AppServices.Main.PropertyChanged += OnMainPropertyChanged;
        AppServices.Main.Settings.PropertyChanged += OnSettingsPropertyChanged;
        Closed += (_, _) =>
        {
            AppServices.Main.PropertyChanged -= OnMainPropertyChanged;
            AppServices.Main.Settings.PropertyChanged -= OnSettingsPropertyChanged;
        };
        Loaded += (_, _) =>
        {
            AnimateEntrance();
            SyncDockState(animate: false);
            if (AppServices.State.Settings.StartMinimized && Environment.GetCommandLineArgs()
                    .Any(arg => arg is "--autostart" or "--minimized"))
                HideToTray();
        };
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ThemeIndex))
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                UpdateThemeGlyph();
                ApplyWindowChromeTheme();
            }));
        }
    }

    private void OnMainPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.CurrentPage))
        {
            var nextKey = AppServices.Main.CurrentNav.Key;
            var changed = !string.Equals(nextKey, _activeNavKey, StringComparison.Ordinal);
            _activeNavKey = nextKey;

            SyncDockState(animate: changed);
            if (changed && IsLoaded)
                AnimatePage();
        }
    }

    private void DockTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string key })
            AppServices.Main.Navigate(key);
    }

    private void SyncDockState(bool animate)
    {
        var key = AppServices.Main.CurrentNav.Key;
        HeaderTitle.Text = key == "dashboard" ? "TrustTunnel" : AppServices.Main.CurrentTitle;

        var index = Math.Max(0, Array.IndexOf(TabKeys, key));
        var trackWidth = DockTrack.ActualWidth > 0 ? DockTrack.ActualWidth : 340.0;
        var slotWidth = trackWidth / TabKeys.Length;
        var targetX = index * slotWidth;

        if (animate && IsLoaded)
        {
            var slide = new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            };
            DockPillShift.BeginAnimation(TranslateTransform.XProperty, slide);
        }
        else
        {
            DockPillShift.BeginAnimation(TranslateTransform.XProperty, null);
            DockPillShift.X = targetX;
        }

        var muted = (Brush?)TryFindResource("TextMuted") ?? Brushes.Gray;
        Button[] buttons = [TabDashboard, TabServers, TabRouting, TabLogs, TabSettings];
        for (var i = 0; i < buttons.Length; i++)
            buttons[i].Foreground = i == index ? Brushes.White : muted;
    }

    private void UpdateThemeGlyph()
    {
        var dark = IsCurrentlyDark();
        ThemeGlyph.Text = dark ? "\uE706" : "\uE708";
        ThemeToggleButton.ToolTip = dark ? "Light theme" : "Dark theme";
    }

    public static bool IsCurrentlyDark() =>
        AppServices.State.Settings.Theme == AppTheme.Dark ||
        (AppServices.State.Settings.Theme == AppTheme.System && ThemeManager.IsSystemDark());

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        var next = IsCurrentlyDark() ? AppTheme.Light : AppTheme.Dark;
        AppServices.Main.Settings.ThemeIndex = (int)next;
        UpdateThemeGlyph();
        SyncDockState(animate: false);
        ApplyWindowChromeTheme();
    }

    private void AnimateEntrance()
    {
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        WindowBorder.BeginAnimation(OpacityProperty, fade);
    }

    private void AnimatePage()
    {
        if (!IsLoaded) return;
        PageShift.BeginAnimation(TranslateTransform.YProperty, null);
        PageShift.Y = 0;

        var fade = new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(170))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
        };
        PageHost.BeginAnimation(OpacityProperty, fade);
    }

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

    private void OnSourceInitialized(object? sender, EventArgs e) => ApplyWindowChromeTheme();

    private void ApplyWindowChromeTheme()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero) return;
            var value = IsCurrentlyDark() ? 1 : 0;
            DwmSetWindowAttribute(handle, 20, ref value, Marshal.SizeOf<int>());
            var corner = 2;
            DwmSetWindowAttribute(handle, 33, ref corner, Marshal.SizeOf<int>());
            var borderNone = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE — no 1px OS window outline
            DwmSetWindowAttribute(handle, 34, ref borderNone, Marshal.SizeOf<int>());
        }
        catch { /* ignore */ }
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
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
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
