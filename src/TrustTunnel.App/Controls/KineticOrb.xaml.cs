using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TrustTunnel.Core.Models;

namespace TrustTunnel.App.Controls;

/// <summary>
/// Zero-allocation, GPU-composited retained-mode kinetic orb.
/// Animates exclusively via RenderTransform, Opacity, and cached Brush/GradientStop colors
/// synced to CompositionTarget.Rendering with duplicate-frame filtering.
/// </summary>
public partial class KineticOrb : UserControl
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(ConnectionState), typeof(KineticOrb),
        new PropertyMetadata(ConnectionState.Disconnected, OnStateChanged));

    public static readonly DependencyProperty HasProfileProperty = DependencyProperty.Register(
        nameof(HasProfile), typeof(bool), typeof(KineticOrb),
        new PropertyMetadata(true, OnHasProfileChanged));

    public static readonly DependencyProperty IsHoveredProperty = DependencyProperty.Register(
        nameof(IsHovered), typeof(bool), typeof(KineticOrb),
        new PropertyMetadata(false));

    public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
        nameof(IsPressed), typeof(bool), typeof(KineticOrb),
        new PropertyMetadata(false));

    public static readonly DependencyProperty PointerOffsetXProperty = DependencyProperty.Register(
        nameof(PointerOffsetX), typeof(double), typeof(KineticOrb),
        new PropertyMetadata(0.0));

    public static readonly DependencyProperty PointerOffsetYProperty = DependencyProperty.Register(
        nameof(PointerOffsetY), typeof(double), typeof(KineticOrb),
        new PropertyMetadata(0.0));

    public static readonly DependencyProperty IsLightThemeProperty = DependencyProperty.Register(
        nameof(IsLightTheme), typeof(bool), typeof(KineticOrb),
        new PropertyMetadata(false));

    public ConnectionState State
    {
        get => (ConnectionState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public bool HasProfile
    {
        get => (bool)GetValue(HasProfileProperty);
        set => SetValue(HasProfileProperty, value);
    }

    public bool IsHovered
    {
        get => (bool)GetValue(IsHoveredProperty);
        set => SetValue(IsHoveredProperty, value);
    }

    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        set => SetValue(IsPressedProperty, value);
    }

    public double PointerOffsetX
    {
        get => (double)GetValue(PointerOffsetXProperty);
        set => SetValue(PointerOffsetXProperty, value);
    }

    public double PointerOffsetY
    {
        get => (double)GetValue(PointerOffsetYProperty);
        set => SetValue(PointerOffsetYProperty, value);
    }

    public bool IsLightTheme
    {
        get => (bool)GetValue(IsLightThemeProperty);
        set => SetValue(IsLightThemeProperty, value);
    }

    private sealed class ParticleSlot
    {
        public required Ellipse Shape;
        public required TranslateTransform Shift;
        public required SolidColorBrush Fill;
        public double Angle;
        public double Radius;
        public double Speed;
        public double Phase;
        public double BaseAlpha;
        public bool UseSecondary;
    }

    private readonly ParticleSlot[] _particles;
    private TimeSpan _lastRenderTime = TimeSpan.MinValue;
    private double _time;
    private bool _running;

    private long _lastTicks;
    private double _smoothedDt = 1.0 / 60.0;
    private Color _lastC1, _lastC2;
    private bool _lastColorsInit;
    private bool _particlesVisible = true;
    private double _r1 = 91, _g1 = 141, _b1 = 239;
    private double _r2 = 139, _g2 = 92, _b2 = 246;
    private double _scale = 1.0;
    private double _arc1, _arc2 = 120, _arc3 = 240;
    private double _speedFactor = 1.0;
    private double _connectedMix, _busyMix;
    private double _shockwave = 1.5;
    private double _bloom;
    private ConnectionState _prevState = ConnectionState.Disconnected;

    public KineticOrb()
    {
        InitializeComponent();
        _particles = BuildParticles();
        UpdateGlyph();
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
    }

    private ParticleSlot[] BuildParticles()
    {
        var rng = new Random(1337);
        var slots = new ParticleSlot[12];
        for (var i = 0; i < slots.Length; i++)
        {
            var size = 3.0 + rng.NextDouble() * 3.0;
            var fill = new SolidColorBrush(Color.FromArgb(0, 91, 141, 239));
            var shift = new TranslateTransform();
            var shape = new Ellipse
            {
                Width = size,
                Height = size,
                Fill = fill,
                Opacity = 0,
                RenderTransform = shift,
            };
            Canvas.SetLeft(shape, 140 - size * 0.5);
            Canvas.SetTop(shape, 140 - size * 0.5);
            ParticleCanvas.Children.Add(shape);

            slots[i] = new ParticleSlot
            {
                Shape = shape,
                Shift = shift,
                Fill = fill,
                Angle = rng.NextDouble() * Math.PI * 2.0,
                Radius = 82 + rng.NextDouble() * 44,
                Speed = (rng.NextDouble() * 0.48 + 0.18) * (i % 2 == 0 ? 1 : -1),
                Phase = rng.NextDouble() * Math.PI * 2.0,
                BaseAlpha = 0.45 + rng.NextDouble() * 0.50,
                UseSecondary = i % 2 == 1,
            };
        }
        return slots;
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not KineticOrb orb) return;
        var next = (ConnectionState)e.NewValue;
        var prev = orb._prevState;
        orb._prevState = next;

        if (next == ConnectionState.Connected && prev != ConnectionState.Connected)
        {
            orb._shockwave = 0.0;
            orb._bloom = 1.0;
        }
        orb.UpdateGlyph();
    }

    private static void OnHasProfileChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is KineticOrb orb) orb.UpdateGlyph();
    }

    private void UpdateGlyph()
    {
        OrbGlyph.Text = !HasProfile
            ? "\uE710"
            : State switch
            {
                ConnectionState.Connected => "\uE83D",
                ConnectionState.Connecting or ConnectionState.Reconnecting => "\uE895",
                ConnectionState.Error => "\uE7BA",
                _ => "\uE7E8",
            };
    }

    private void Start()
    {
        if (_running) return;
        _running = true;
        _lastRenderTime = TimeSpan.MinValue;
        CompositionTarget.Rendering += OnRendering;
    }

    private void Stop()
    {
        if (!_running) return;
        _running = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (e is not RenderingEventArgs args) return;
        if (args.RenderingTime == _lastRenderTime) return;
        _lastRenderTime = args.RenderingTime;

        var nowTicks = System.Diagnostics.Stopwatch.GetTimestamp();
        var rawDt = _lastTicks == 0
            ? 1.0 / 60.0
            : (double)(nowTicks - _lastTicks) / System.Diagnostics.Stopwatch.Frequency;
        _lastTicks = nowTicks;
        if (rawDt > 0.1) rawDt = 1.0 / 60.0;
        rawDt = Math.Clamp(rawDt, 0.001, 0.033);
        _smoothedDt += (rawDt - _smoothedDt) * 0.25;
        var dt = _smoothedDt;
        _time += dt;

        // Smooth state RGB interpolation
        var (tr1, tg1, tb1, tr2, tg2, tb2) = State switch
        {
            ConnectionState.Connected => (16.0, 217.0, 155.0, 6.0, 182.0, 212.0),
            ConnectionState.Connecting or ConnectionState.Reconnecting or ConnectionState.Disconnecting
                => (251.0, 191.0, 36.0, 245.0, 158.0, 11.0),
            ConnectionState.Error => (251.0, 113.0, 133.0, 225.0, 29.0, 72.0),
            _ => (91.0, 141.0, 239.0, 139.0, 92.0, 246.0),
        };
        var k = 1.0 - Math.Exp(-6.0 * dt);
        _r1 += (tr1 - _r1) * k; _g1 += (tg1 - _g1) * k; _b1 += (tb1 - _b1) * k;
        _r2 += (tr2 - _r2) * k; _g2 += (tg2 - _g2) * k; _b2 += (tb2 - _b2) * k;
        if (Math.Abs(tr1 - _r1) < 0.5 && Math.Abs(tg1 - _g1) < 0.5 && Math.Abs(tb1 - _b1) < 0.5)
        {
            _r1 = tr1; _g1 = tg1; _b1 = tb1;
        }
        if (Math.Abs(tr2 - _r2) < 0.5 && Math.Abs(tg2 - _g2) < 0.5 && Math.Abs(tb2 - _b2) < 0.5)
        {
            _r2 = tr2; _g2 = tg2; _b2 = tb2;
        }

        var c1 = Color.FromRgb((byte)Math.Round(_r1), (byte)Math.Round(_g1), (byte)Math.Round(_b1));
        var c2 = Color.FromRgb((byte)Math.Round(_r2), (byte)Math.Round(_g2), (byte)Math.Round(_b2));

        if (!_lastColorsInit || c1 != _lastC1 || c2 != _lastC2)
        {
            _lastC1 = c1;
            _lastC2 = c2;
            _lastColorsInit = true;

            SphereStop1.Color = c1;
            SphereStop2.Color = c2;
            HaloStop0.Color = c1;
            HaloStop1.Color = Color.FromArgb(88, c1.R, c1.G, c1.B);
            HaloStop2.Color = Color.FromArgb(0, c1.R, c1.G, c1.B);
            Aurora2Stop0.Color = c2;
            Aurora2Stop1.Color = Color.FromArgb(0, c2.R, c2.G, c2.B);
            GlowStop0.Color = c1;
            GlowStop1.Color = Color.FromArgb(64, c2.R, c2.G, c2.B);
            GlowStop2.Color = Color.FromArgb(0, c1.R, c1.G, c1.B);
            Arc1Tail.Color = Color.FromArgb(0, c1.R, c1.G, c1.B);
            Arc1Head.Color = Color.FromArgb(220, c1.R, c1.G, c1.B);
            Arc2Tail.Color = Color.FromArgb(0, c2.R, c2.G, c2.B);
            Arc2Head.Color = Color.FromArgb(195, c2.R, c2.G, c2.B);
            Arc3Tail.Color = Color.FromArgb(0, c1.R, c1.G, c1.B);
            Arc3Head.Color = Color.FromArgb(155, c1.R, c1.G, c1.B);
            Ripple1Brush.Color = c1;
            Ripple2Brush.Color = c1;
            Ripple3Brush.Color = c1;
            ShockwaveBrush.Color = c1;
            for (var i = 0; i < _particles.Length; i++)
                _particles[i].Fill.Color = _particles[i].UseSecondary ? c2 : c1;
        }

        // Mix factors
        var isConn = State == ConnectionState.Connected ? 1.0 : 0.0;
        var isBusy = State is ConnectionState.Connecting or ConnectionState.Reconnecting
            or ConnectionState.Disconnecting ? 1.0 : 0.0;
        _connectedMix += (isConn - _connectedMix) * (1.0 - Math.Exp(-4.5 * dt));
        _busyMix += (isBusy - _busyMix) * (1.0 - Math.Exp(-5.5 * dt));

        // Smooth monotonic non-bouncing scale (zero overshoot, zero sideways jumping)
        var targetScale = IsPressed ? 0.96 : IsHovered ? 1.025 : 1.0;
        var sk = 1.0 - Math.Exp(-12.0 * dt);
        _scale += (targetScale - _scale) * sk;

        SphereScale.ScaleX = _scale;
        SphereScale.ScaleY = _scale;
        SphereShift.X = 0;
        SphereShift.Y = 0;

        // Breathing halo & drifting secondary aurora
        var breathSpeed = _busyMix > 0.4 ? 3.2 : _connectedMix > 0.4 ? 1.65 : 1.05;
        var breath = 1.0 + Math.Sin(_time * breathSpeed) * (0.055 + _busyMix * 0.035) + _bloom * 0.12;
        HaloScale.ScaleX = breath;
        HaloScale.ScaleY = breath;
        Halo.Opacity = (IsLightTheme ? 0.34 : 0.48) + Math.Sin(_time * breathSpeed) * 0.10 + _bloom * 0.20;

        Aurora2Shift.X = Math.Cos(_time * 0.45) * 16.0;
        Aurora2Shift.Y = Math.Sin(_time * 0.36) * 14.0;
        Aurora2.Opacity = IsLightTheme ? 0.22 : 0.32;

        // Counter-rotating orbital arcs
        var targetSpeed = isBusy > 0.5 ? 3.6 : isConn > 0.5 ? 0.92 : 0.46;
        _speedFactor += (targetSpeed - _speedFactor) * (1.0 - Math.Exp(-4.0 * dt));
        _arc1 = (_arc1 + dt * 44.0 * _speedFactor) % 360.0;
        _arc2 = (_arc2 - dt * 32.0 * _speedFactor) % 360.0;
        _arc3 = (_arc3 + dt * 21.0 * _speedFactor) % 360.0;

        Arc1Rotate.Angle = _arc1;
        Arc2Rotate.Angle = _arc2;
        Arc3Rotate.Angle = _arc3;
        var arcScale = 1.0 - _busyMix * 0.07 + _connectedMix * 0.04;
        Arc1Scale.ScaleX = Arc1Scale.ScaleY = arcScale;
        Arc2Scale.ScaleX = Arc2Scale.ScaleY = arcScale;
        Arc3Scale.ScaleX = Arc3Scale.ScaleY = arcScale;

        // Busy glyph rotation
        GlyphRotate.Angle = State is ConnectionState.Connecting or ConnectionState.Reconnecting
            ? (_time * 180.0) % 360.0
            : 0.0;

        // Sonar ripples when Connected
        if (_connectedMix > 0.02)
        {
            UpdateRipple(Ripple1, Ripple1Scale, 0.0, c1);
            UpdateRipple(Ripple2, Ripple2Scale, 1.0 / 3.0, c1);
            UpdateRipple(Ripple3, Ripple3Scale, 2.0 / 3.0, c1);
        }
        else
        {
            Ripple1.Opacity = 0;
            Ripple2.Opacity = 0;
            Ripple3.Opacity = 0;
        }

        // Celebratory shockwave burst
        if (_shockwave < 1.0)
        {
            _shockwave += dt * 1.2;
            var p = Math.Clamp(_shockwave, 0.0, 1.0);
            var eased = 1.0 - Math.Pow(1.0 - p, 3.0);
            ShockwaveScale.ScaleX = ShockwaveScale.ScaleY = 1.0 + eased * 1.15;
            Shockwave.Opacity = (1.0 - p) * 0.85;
        }
        else
        {
            Shockwave.Opacity = 0;
        }

        if (_bloom > 0.001) _bloom *= Math.Exp(-3.0 * dt);
        else _bloom = 0;

        // Orbiting glowing particles
        var pv = Math.Max(_connectedMix, _busyMix * 0.72);
        if (pv > 0.02)
        {
            _particlesVisible = true;
            for (var i = 0; i < _particles.Length; i++)
            {
                var pt = _particles[i];
                var ang = pt.Angle + _time * pt.Speed;
                var dist = pt.Radius + Math.Sin(_time * 1.5 + pt.Phase) * 5.0;
                pt.Shift.X = Math.Cos(ang) * dist;
                pt.Shift.Y = Math.Sin(ang) * dist;
                var twinkle = 0.45 + 0.55 * (0.5 + 0.5 * Math.Sin(_time * 2.4 + pt.Phase));
                pt.Shape.Opacity = pt.BaseAlpha * twinkle * pv;
            }
        }
        else if (_particlesVisible)
        {
            _particlesVisible = false;
            for (var i = 0; i < _particles.Length; i++)
                _particles[i].Shape.Opacity = 0;
        }
    }

    private void UpdateRipple(Ellipse ripple, ScaleTransform scale, double offset, Color c1)
    {
        var p = ((_time * 0.40) + offset) % 1.0;
        var eased = 1.0 - Math.Pow(1.0 - p, 2.2);
        var s = 1.0 + eased * 1.02;
        scale.ScaleX = s;
        scale.ScaleY = s;
        ripple.Opacity = (1.0 - p) * (1.0 - p) * 0.62 * _connectedMix;
    }

    private static void StepSpring(ref double value, ref double vel, double target,
        double stiffness, double damping, double dt)
    {
        var accel = (target - value) * stiffness - vel * damping;
        vel += accel * dt;
        value += vel * dt;
    }
}
