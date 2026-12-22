using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace TrustTunnel.App.Controls;

/// <summary>
/// Animates an expander content container to its exact measured height with CubicEase
/// (no MaxHeight=6000 snap, no ScaleTransform text squishing, no overshoot bounce).
/// </summary>
public static class SmoothExpander
{
    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.RegisterAttached(
            "IsOpen",
            typeof(bool),
            typeof(SmoothExpander),
            new PropertyMetadata(false, OnIsOpenChanged));

    public static bool GetIsOpen(DependencyObject obj) => (bool)obj.GetValue(IsOpenProperty);
    public static void SetIsOpen(DependencyObject obj, bool value) => obj.SetValue(IsOpenProperty, value);

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement host || VisualTreeHelper.GetChildrenCount(host) == 0) return;
        if (VisualTreeHelper.GetChild(host, 0) is not UIElement child) return;

        var open = (bool)e.NewValue;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        if (!host.IsLoaded)
        {
            host.BeginAnimation(FrameworkElement.HeightProperty, null);
            host.BeginAnimation(UIElement.OpacityProperty, null);
            host.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            host.Height = open ? double.NaN : 0;
            host.Opacity = open ? 1 : 0;
            return;
        }

        if (open)
        {
            var startH = host.Visibility == Visibility.Visible ? host.ActualHeight : 0.0;
            host.Visibility = Visibility.Visible;

            var availW = host.ActualWidth > 0
                ? host.ActualWidth
                : (host.Parent as FrameworkElement)?.ActualWidth ?? 360.0;
            child.Measure(new Size(Math.Max(1, availW), double.PositiveInfinity));
            var targetH = Math.Max(0, child.DesiredSize.Height);

            var hAnim = new DoubleAnimation(startH, targetH, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = ease,
            };
            hAnim.Completed += (_, _) =>
            {
                if (GetIsOpen(host))
                {
                    host.BeginAnimation(FrameworkElement.HeightProperty, null);
                    host.Height = double.NaN;
                }
            };

            var oAnim = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = ease,
            };

            host.BeginAnimation(FrameworkElement.HeightProperty, hAnim);
            host.BeginAnimation(UIElement.OpacityProperty, oAnim);
        }
        else
        {
            var startH = host.ActualHeight;
            var hAnim = new DoubleAnimation(startH, 0.0, TimeSpan.FromMilliseconds(190))
            {
                EasingFunction = ease,
            };
            hAnim.Completed += (_, _) =>
            {
                if (!GetIsOpen(host))
                {
                    host.BeginAnimation(FrameworkElement.HeightProperty, null);
                    host.Height = 0;
                    host.Visibility = Visibility.Collapsed;
                }
            };

            var oAnim = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(140))
            {
                EasingFunction = ease,
            };

            host.BeginAnimation(FrameworkElement.HeightProperty, hAnim);
            host.BeginAnimation(UIElement.OpacityProperty, oAnim);
        }
    }
}
