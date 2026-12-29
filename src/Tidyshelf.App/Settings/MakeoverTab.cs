using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.App.Makeover;
using Tidyshelf.Core.Desktop;
using Tidyshelf.Core.Looks;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement MakeoverTab()
    {
        var on = Options.Makeover;
        void Again() => Reload();
        _host.MakeoverChanged += Again;
        _whenLeaving.Add(() => _host.MakeoverChanged -= Again);

        var title = new TextBlock { Text = on ? L.T("Your new dock and Start menu are on") : L.T("A new Start menu and taskbar"), FontSize = 24, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        var words = Ui.Text(on
            ? L.T("Press the Windows key to open Start. Right-click an app on the dock to pin or close it, and drag to change the order.")
            : L.T("A glass dock takes the place of the Windows taskbar, and the Windows key opens Tidyshelf's Start menu. You can go back at any time."));
        var action = on ? Ui.Button(L.T("Go back to the Windows taskbar and Start"), () => _host.SetMakeover(false)) : Ui.Primary(L.T("Turn it on"), () => _host.SetMakeover(true));
        action.Margin = new Thickness(0, 10, 0, 0);
        var hero = Ui.Stack(DockPicture(), title, words, action);
        hero.Margin = new Thickness(0, 6, 0, 8);

        return Ui.Stack(
            Ui.ColourCard(hero, "AuroraFill"),
            Ui.Card(
                Ui.Switch(L.T("Start with Windows"), Options.StartWithWindows, SetStartup, L.T("Then the dock is also there after a restart.")),
                Ui.Hint(L.T("The Windows taskbar is only hidden, never removed. It comes back when Tidyshelf quits, is uninstalled or stops by accident.")),
                Ui.Hint(L.T("The small arrow on the dock shows the Windows taskbar for a moment, for icons that are only there.")),
                Ui.Hint(L.T("While a program that runs as administrator is in front, the Windows key opens the Windows Start menu. Windows does not let other programs change that."))));
    }

    /// <summary>The real dock's glass with the first pinned apps, on a wallpaper.</summary>
    private static Border DockPicture()
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
        var start = DockWindow.StartMark(24);
        start.Margin = new Thickness(4, 0, 12, 0);
        row.Children.Add(start);
        foreach (var colour in new[] { "#3E8BFF", "#FF7A59", "#22B8A6", "#8B5CF6", "#F5B83D", "#EC5C9A" })
            row.Children.Add(new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(10), Margin = new Thickness(6, 0, 6, 0), Background = GlassBrushes.Fill((Color)ColorConverter.ConvertFromString(colour)) });
        var time = new TextBlock { Text = DateTime.Now.ToShortTimeString(), FontWeight = FontWeights.SemiBold, Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        row.Children.Add(time);
        var dock = new LiquidPane(ownInk: true)
        {
            Child = row, Height = 56, Glass = new GlassLook(20, 14, LiquidPane.Shadow, 0x10143A, 0.08),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 14),
        };
        var scene = BoxPreview.Scene(dock, 560, 150, "Night Peaks");
        (scene.HorizontalAlignment, scene.Margin) = (HorizontalAlignment.Left, new Thickness(0, 0, 0, 14));
        return scene;
    }
}
