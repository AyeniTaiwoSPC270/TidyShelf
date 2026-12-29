using Tidyshelf.Core.Looks;
using System.Windows;
using System.Windows.Media;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement AppearanceTab()
    {
        var style = Options.Style;
        (string, TitleMode)[] titles = [(L.T("Always"), TitleMode.Always), (L.T("When pointing at the box"), TitleMode.Hover), (L.T("Never"), TitleMode.Never)];
        var fonts = Fonts.SystemFontFamilies.Select(f => f.Source).Order().Select(f => (f, f));
        return Ui.Stack(
            Ui.Text(L.T("Glass finish")),
            Ui.Row(
                Ui.Button(L.T("Clear"), () => UseFinish(GlassFinish.Clear)),
                Ui.Button(L.T("Frost"), () => UseFinish(GlassFinish.Frost)),
                Ui.Button(L.T("Night"), () => UseFinish(GlassFinish.Night))),
            Ui.Field(L.T("Box colour (#RRGGBB)"), style.Color, v => { style.Color = v; Apply(); }),
            Ui.Slider(L.T("Opacity"), style.Opacity, 0.05, 1, v => { style.Opacity = v; Apply(); }),
            Ui.Check(L.T("Fade when the pointer is away"), style.FadeWhenAway, v => { style.FadeWhenAway = v; Apply(); }),
            Ui.Slider(L.T("Opacity when away"), style.AwayOpacity, 0.05, 1, v => { style.AwayOpacity = v; Apply(); }),
            Ui.Choice(L.T("Title font"), fonts, style.TitleFont, v => { style.TitleFont = v; Apply(); }),
            Ui.Slider(L.T("Title size"), style.TitleSize, 9, 18, v => { style.TitleSize = v; Apply(); }),
            Ui.Choice(L.T("Show titles"), titles, style.Titles, v => { style.Titles = v; Apply(); }),
            Ui.Choice(L.T("Show titles in tab mode"), titles, style.TabTitles, v => { style.TabTitles = v; Apply(); }),
            Ui.Check(L.T("Borders"), style.Border, v => { style.Border = v; Apply(); }),
            Ui.Check(L.T("Rounded corners"), style.RoundedCorners, v => { style.RoundedCorners = v; Apply(); }),
            Ui.Check(L.T("Glass effect (may not work on every Windows version)"), style.Glass, v => { style.Glass = v; Apply(); }),
            Ui.Check(L.T("Arrows on shortcuts"), style.ShortcutArrows, v => { style.ShortcutArrows = v; Apply(); }),
            Ui.Check(L.T("Shadows behind labels"), style.LabelShadows, v => { style.LabelShadows = v; Apply(); }),
            Ui.Choice(L.T("Right-click menu"), [(L.T("Windows 11 style"), MenuStyle.FollowSystem), (L.T("Classic"), MenuStyle.Classic)], Options.MenuStyle,
                v => { Options.MenuStyle = v; Apply(); }));
    }

    private void UseFinish(GlassFinish finish)
    {
        Glass.Apply(Options.Style, finish);
        Apply();
        // The colour and opacity controls below have to show the new values.
        Reload();
    }
}
