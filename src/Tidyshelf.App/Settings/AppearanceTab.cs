using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private static readonly string[] Swatches =
        ["#10143A", "#0B2A45", "#0F4C5C", "#14402C", "#5A4A12", "#6A2E16", "#6B1530", "#4A1A5E", "#241B3D", "#16181B", "#5A6272", "#F4F6FF"];

    /// <summary>Redraws the picture of a box on the page, when there is one.</summary>
    private Action? _preview;

    private UIElement AppearanceTab()
    {
        var style = Options.Style;
        var scene = BoxPreview.Scene(new Grid(), 250, 300, "Blue Ridge");
        _preview = () => scene.Child = BoxPreview.Box(Options.Style, L.T("School"), 210, 190, 6);
        _preview();
        scene.Margin = new Thickness(0, 0, 22, 0);
        scene.VerticalAlignment = VerticalAlignment.Top;

        var fonts = Fonts.SystemFontFamilies.Select(f => f.Source).Order().Select(f => (f, f));
        var controls = Ui.Stack(
            Ui.Text(L.T("Glass finish")),
            Ui.Wrap(
                Ui.Button(L.T("Clear"), () => UseFinish(GlassFinish.Clear)),
                Ui.Button(L.T("Frost"), () => UseFinish(GlassFinish.Frost)),
                Ui.Button(L.T("Night"), () => UseFinish(GlassFinish.Night))),
            Ui.Text(L.T("Box colour")),
            ColourRow(style.Color, v => { style.Color = v; Apply(); Reload(); }),
            Ui.Slider(L.T("Opacity"), style.Opacity, 0.05, 1, v => { style.Opacity = v; Apply(); }),
            Ui.Switch(L.T("Fade when the pointer is away"), style.FadeWhenAway, v => { style.FadeWhenAway = v; Apply(); }),
            Ui.Slider(L.T("Opacity when away"), style.AwayOpacity, 0.05, 1, v => { style.AwayOpacity = v; Apply(); }),
            Ui.Choice(L.T("Title font"), fonts, style.TitleFont, v => { style.TitleFont = v; Apply(); }),
            Ui.Slider(L.T("Title size"), style.TitleSize, 9, 20, v => { style.TitleSize = Math.Round(v); Apply(); }, v => $"{v:0}"));
        var look = new DockPanel { Children = { scene, controls } };

        UIElement Title(TitleMode mode)
        {
            var box = BoxPreview.Box(new BoxStyle { TitleSize = 13 }, mode == TitleMode.Never ? null : L.T("Files"), 120, 76, 3, 24);
            if (mode != TitleMode.Hover) return BoxPreview.Scene(box, 150, 96, "Campus Blue");
            box.Opacity = 0.85;
            var pointer = new System.Windows.Shapes.Path { Data = Geometry.Parse("M0,0 L0,17 L4.5,13 L8,20 L11,18.5 L7.5,12 L13,11.5 Z"), Fill = Brushes.White, Stroke = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 22, 0) };
            return BoxPreview.Scene(new Grid { Children = { box, pointer } }, 150, 96, "Campus Blue");
        }

        return Ui.Stack(
            Ui.Section(L.T("Colour and font"), look),
            Ui.Section(L.T("Titles"),
                Ui.Pictures([(L.T("Always"), TitleMode.Always, Title(TitleMode.Always)), (L.T("When pointing at the box"), TitleMode.Hover, Title(TitleMode.Hover)), (L.T("Never"), TitleMode.Never, Title(TitleMode.Never))],
                    style.Titles, v => { style.Titles = v; Apply(); }),
                Ui.Choice(L.T("Show titles in tab mode"), [(L.T("Always"), TitleMode.Always), (L.T("When pointing at the box"), TitleMode.Hover), (L.T("Never"), TitleMode.Never)],
                    style.TabTitles, v => { style.TabTitles = v; Apply(); })),
            Ui.Section(L.T("Details"),
                Ui.Switch(L.T("Glass blur"), style.Glass, v => { style.Glass = v; Apply(); }, L.T("Blurs the wallpaper behind boxes. Turn it off if moving boxes feels slow.")),
                Ui.Switch(L.T("Rounded corners"), style.RoundedCorners, v => { style.RoundedCorners = v; Apply(); }),
                Ui.Switch(L.T("Bright edge"), style.Border, v => { style.Border = v; Apply(); }),
                Ui.Switch(L.T("Arrows on shortcuts"), style.ShortcutArrows, v => { style.ShortcutArrows = v; Apply(); }),
                Ui.Switch(L.T("Shadows behind labels"), style.LabelShadows, v => { style.LabelShadows = v; Apply(); }),
                Ui.Choice(L.T("Right-click menu"), [(L.T("Windows 11 style"), MenuStyle.FollowSystem), (L.T("Classic"), MenuStyle.Classic)], Options.MenuStyle,
                    v => { Options.MenuStyle = v; Apply(); })));
    }

    private static WrapPanel ColourRow(string current, Action<string> pick)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 8) };
        Button Dot(object? inside, Brush fill, string name, Action click)
        {
            var dot = Ui.IconButton(Icons.Check, name, click, 32);
            (dot.Content, dot.Background, dot.Margin) = (inside, fill, new Thickness(0, 0, 8, 6));
            return dot;
        }
        foreach (var colour in Swatches)
        {
            var on = colour.Equals(current, StringComparison.OrdinalIgnoreCase);
            var dark = colour == "#F4F6FF" ? new SolidColorBrush(Color.FromRgb(16, 22, 61)) : null;
            row.Children.Add(Dot(on ? Icons.Get(Icons.Check, 16, dark, 3) : null, new SolidColorBrush(BoxPreview.Parse(colour, "#000000")), colour, () => pick(colour)));
        }
        var rainbow = new LinearGradientBrush([new(Colors.Red, 0), new(Colors.Gold, .3), new(Colors.LimeGreen, .5), new(Colors.DodgerBlue, .75), new(Colors.Magenta, 1)], new Point(0, 0), new Point(1, 1));
        row.Children.Add(Dot(Swatches.Contains(current, StringComparer.OrdinalIgnoreCase) ? null : Icons.Get(Icons.Check, 16, null, 3), rainbow, L.T("Another colour"), () =>
        {
            var now = BoxPreview.Parse(current, "#10143A");
            using var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true, Color = System.Drawing.Color.FromArgb(now.R, now.G, now.B) };
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) pick($"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}");
        }));
        return row;
    }

    private void UseFinish(GlassFinish finish)
    {
        Glass.Apply(Options.Style, finish);
        Apply();
        // The colour and opacity controls have to show the new values.
        Reload();
    }
}
