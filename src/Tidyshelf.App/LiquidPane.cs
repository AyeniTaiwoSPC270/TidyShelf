using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Tidyshelf.App.Wallpapers;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App;

/// <summary>
/// Liquid glass around its child. It draws what lies behind it on the desktop, or on the
/// <see cref="Stage"/> it is placed on, and follows along when it is moved.
/// </summary>
internal sealed class LiquidPane : Decorator
{
    /// <summary>Room a window has to leave around the glass for its shadow.</summary>
    public const double Shadow = 26;

    /// <summary>A picture to stand on instead of the desktop, for previews. Everything inside the element inherits it.</summary>
    public sealed record StagePicture(FrameworkElement Element, GlassBackdrop Picture, double Scale);

    public static readonly DependencyProperty Stage = DependencyProperty.RegisterAttached("Stage", typeof(StagePicture), typeof(LiquidPane),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    private static int? _colour;
    private static double _amount;
    private static event Action? Recoloured;

    /// <summary>The glass colour of the dock, Start and widgets. The usual one takes its colour from the wallpaper instead.</summary>
    public static void Use(Settings settings)
    {
        var colour = SettingsUi.BoxPreview.Parse(settings.Glass, Settings.UsualGlass);
        _colour = settings.Glass == Settings.UsualGlass ? null : colour.R << 16 | colour.G << 8 | colour.B;
        _amount = Math.Clamp(settings.GlassAmount, 0, 1);
        Recoloured?.Invoke();
    }

    private GlassLook _look = Look(new BoxStyle());
    private readonly bool _ownInk;
    private bool _dark;
    private Window? _window;

    public LiquidPane(bool ownInk = false)
    {
        _ownInk = ownInk;
        if (ownInk) GlassBrushes.SetDark(this, false);
        Loaded += (_, _) =>
        {
            DesktopBackdrop.Changed += InvalidateVisual;
            Recoloured += InvalidateVisual;
            _window = Window.GetWindow(this);
            if (_window != null && GetValue(Stage) == null) _window.LocationChanged += OnMoved;
        };
        Unloaded += (_, _) =>
        {
            DesktopBackdrop.Changed -= InvalidateVisual;
            Recoloured -= InvalidateVisual;
            if (_window != null) _window.LocationChanged -= OnMoved;
        };
    }

    public GlassLook Glass { get => _look; set { _look = value; InvalidateVisual(); } }

    /// <summary>The glass for a box style, in device-independent units.</summary>
    public static GlassLook Look(BoxStyle style)
    {
        var colour = SettingsUi.BoxPreview.Parse(style.Color, "#FFFFFF");
        return new(style.RoundedCorners ? GlassBrushes.Radius : 0, 16, Shadow, colour.R << 16 | colour.G << 8 | colour.B, Math.Clamp(style.Opacity, 0, 1), Shine: style.Border ? 1 : 0.35);
    }

    /// <summary>Lets clicks on the shadow go to the box or widget next to it, instead of being lost.</summary>
    public static void LetShadowThrough(Window window) => window.SourceInitialized += (_, _) =>
        System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(window).Handle)!.AddHook((IntPtr handle, int message, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (message != 0x84 /* hit test */) return IntPtr.Zero;
            var at = window.PointFromScreen(new Point((short)(l.ToInt64() & 0xFFFF), (short)(l.ToInt64() >> 16 & 0xFFFF)));
            if (new System.Windows.Rect(Shadow, Shadow, Math.Max(0, window.ActualWidth - 2 * Shadow), Math.Max(0, window.ActualHeight - 2 * Shadow)).Contains(at)) return IntPtr.Zero;
            handled = true;
            return new IntPtr(-1);
        });

    private void OnMoved(object? sender, EventArgs e) => InvalidateVisual();

    /// <summary>Whether text on a pane at this place, in screen units, should be white.</summary>
    public static bool WantsWhiteText(Core.Model.Rect at, GlassLook look)
    {
        var scale = Interop.Shell.Scale;
        var origin = DesktopBackdrop.Origin;
        var light = LiquidGlass.Brightness(DesktopBackdrop.Current, (int)(at.X * scale) - origin.X, (int)(at.Y * scale) - origin.Y, (int)(at.W * scale), (int)(at.H * scale));
        return LiquidGlass.WantsWhiteText(light, look);
    }

    /// <summary>Changes the colours of the contents after drawing, because drawing may not change them.</summary>
    private void UseInk(bool dark)
    {
        if (dark == _dark) return;
        _dark = dark;
        Dispatcher.BeginInvoke(() => GlassBrushes.SetDark(this, _dark));
    }

    protected override void OnRender(DrawingContext draw)
    {
        if (ActualWidth < 4 || ActualHeight < 4 || PresentationSource.FromVisual(this) is not { CompositionTarget: { } target }) return;
        GlassBackdrop? behind;
        System.Windows.Rect place;
        if (GetValue(Stage) is StagePicture stage)
        {
            if (!stage.Element.IsAncestorOf(this)) return;
            place = TransformToAncestor(stage.Element).TransformBounds(new(RenderSize));
            place.Scale(stage.Scale, stage.Scale);
            behind = stage.Picture;
        }
        else
        {
            var corner = PointToScreen(new Point(0, 0));
            var origin = DesktopBackdrop.Origin;
            place = new(corner.X - origin.X, corner.Y - origin.Y, ActualWidth * target.TransformToDevice.M11, ActualHeight * target.TransformToDevice.M22);
            behind = DesktopBackdrop.Current;
        }

        var scale = place.Width / ActualWidth;
        int x = (int)Math.Round(place.X), y = (int)Math.Round(place.Y), w = (int)Math.Round(place.Width), h = (int)Math.Round(place.Height);
        var margin = (int)Math.Round(_look.Margin * scale);
        var look = _look with { Radius = _look.Radius * scale, Bevel = _look.Bevel * scale, Margin = margin };
        // With nothing to blur, clear glass would leave text on a busy picture, so it gets some night in it.
        if (behind == null) look = look with { Tint = look.TintAmount < 0.2 ? 0x1A1F33 : look.Tint, TintAmount = Math.Max(look.TintAmount, 0.5) };
        else if (_ownInk)
        {
            var light = LiquidGlass.Brightness(behind, x, y, w, h);
            if (_colour is { } own)
            {
                look = LiquidGlass.ForWhiteText(look with { Tint = own, TintAmount = Math.Max(look.TintAmount, _amount) }, light);
                UseInk(dark: true);
            }
            // Light glass from the middle up: darkening a pale wallpaper only makes it muddy.
            else if (light > 130) look = look with { Tint = 0xFFFFFF, TintAmount = Math.Max(look.TintAmount, Math.Clamp((190 - light) / (255 - light), 0.12, 0.6)) };
            else look = LiquidGlass.ForWhiteText(look with { Tint = LiquidGlass.DeepColour(behind, x, y, w, h) }, light);
            if (_colour == null) UseInk(dark: light <= 130);
        }
        if (_ownInk && behind == null) UseInk(dark: true);

        int width = w + 2 * margin, height = h + 2 * margin;
        if (width <= 0 || height <= 0) return;
        var picture = BitmapSource.Create(width, height, 96, 96, PixelFormats.Pbgra32, null, LiquidGlass.Render(behind, x - margin, y - margin, width, height, look), width * 4);
        draw.DrawImage(picture, new System.Windows.Rect(-margin / scale, -margin / scale, width / scale, height / scale));
    }
}
