using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Tidyshelf.Core.Looks;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement ScenesTab()
    {
        var state = _host.Boxes.State;
        var all = state.Scenes.Concat(Scene.BuiltIn).ToList();
        var page = Ui.Stack(Ui.Section(L.T("Change the whole look in one click"),
            Ui.Hint(L.T("A scene sets the wallpaper, the boxes, the glass of the dock, Start and widgets, and the mouse pointer.")),
            Ui.Pictures(all.Select(s => (s.Name, s, (UIElement)ScenePicture(s))), all.FirstOrDefault(s => s.IsOn(state))!, s => { _host.ApplyScene(s); Reload(); }),
            Ui.Wrap(
                Ui.Primary(L.T("Save my look as a scene"), () =>
                {
                    if (Ui.Prompt(L.T("Scene name"))?.Trim() is not { Length: > 0 } name) return;
                    _host.SaveScene(name);
                    Reload();
                }),
                Ui.Button(L.T("Undo scene"), () => { _host.UndoScene(); Reload(); }))));
        if (state.Scenes.Count > 0)
            page.Children.Add(Ui.Section(L.T("My scenes"), [.. state.Scenes.Select(scene => Ui.Line(scene.Name,
                Ui.IconButton(Icons.Trash, L.F("Delete the scene {0}", scene.Name), () =>
                {
                    state.Scenes.Remove(scene);
                    _host.Boxes.Changed();
                    Reload();
                }, bare: true)))]));
        return page;
    }

    /// <summary>A small desktop: two boxes and a dock on the scene's wallpaper.</summary>
    private static Border ScenePicture(Scene scene)
    {
        var glass = BoxPreview.Parse(scene.Glass, Settings.UsualGlass);
        var dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        foreach (var colour in new[] { "#7C5CFF", "#3EA6FF", "#FF7A6B", "#25C2AE", "#F5B83D" })
            dots.Children.Add(new Border { Width = 13, Height = 13, CornerRadius = new CornerRadius(4), Margin = new Thickness(3, 0, 3, 0), Background = GlassBrushes.Fill(BoxPreview.Parse(colour, colour)) });
        var dock = new LiquidPane
        {
            Child = dots, Width = 120, Height = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8),
            Glass = new GlassLook(10, 7, 7, glass.R << 16 | glass.G << 8 | glass.B, Math.Max(0.12, scene.GlassAmount)),
        };
        var large = BoxPreview.Box(scene.Boxes, null, 92, 74, 4, 22);
        (large.HorizontalAlignment, large.VerticalAlignment, large.Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(14, 14, 0, 0));
        var small = BoxPreview.Box(scene.Boxes, null, 92, 44, 2, 22);
        (small.HorizontalAlignment, small.VerticalAlignment, small.Margin) = (HorizontalAlignment.Left, VerticalAlignment.Top, new Thickness(120, 14, 0, 0));

        var picture = scene.Picture ?? scene.Wallpapers.Values.FirstOrDefault(File.Exists);
        var view = BoxPreview.Scene(new Grid { Children = { large, small, dock } }, 240, 140, picture);
        if (scene.Wallpaper?.Split(':') is ["builtin", var from, var to]) view.Background = new LinearGradientBrush(BoxPreview.Parse(from, "#101214"), BoxPreview.Parse(to, "#3A4048"), 45);
        return view;
    }

    private UIElement ModesTab()
    {
        var state = _host.Boxes.State;
        void Again() => Reload();
        _host.ModeChanged += Again;
        _whenLeaving.Add(() => _host.ModeChanged -= Again);

        var title = new TextBlock { Text = L.T("A desktop for everything you do"), FontSize = 24, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        var hero = Ui.Stack(title, Ui.Text(L.T("Each mode has its own boxes, widgets and look. A new one starts as a copy of this desktop, and you change it from there. Your files stay where they are.")));
        hero.Margin = new Thickness(0, 6, 0, 8);
        var page = Ui.Stack(Ui.ColourCard(hero, "AuroraFill"));

        if (state.Modes.Count > 0)
            page.Children.Add(Ui.Section(L.T("My modes"),
            [
                .. state.Modes.Select(ModeLine),
                Ui.Hint(Options.NextModeKey.Length > 0 ? L.F("Switch here, from the dock, or with {0}.", Options.NextModeKey) : L.T("Switch here or from the dock.")),
            ]));

        var tiles = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, -10, 10) };
        void Add(string icon, string name, string line, string scene, string style, params string[] widgets)
        {
            if (state.Modes.Any(m => m.Name == name)) return;
            tiles.Children.Add(Ui.Tile(icon, name, line, () => _host.AddMode(name, widgets, Scene.BuiltIn.First(s => s.Name == scene)), style));
        }
        Add(Icons.Note, L.T("School"), L.T("Timetable, notes and a focus timer"), "Harbour", "PrimaryButton", "schedule", "notes", "pomodoro");
        Add(Icons.Folder, L.T("Work"), L.T("Clock, reminders and quick tools, in calm grey"), "Graphite", "TealButton", "clock", "schedule", "tools");
        Add(Icons.Play, L.T("Gaming"), L.T("Only the clock and your music"), "Lilac", "ClearButton", "clock", "music");
        tiles.Children.Add(Ui.Tile(Icons.Plus, L.T("Your own"), L.T("A copy of this desktop with your name for it"), () =>
        {
            if (Ui.Prompt(L.T("Mode name"))?.Trim() is { Length: > 0 } name) _host.AddMode(name, null, null);
        }));
        page.Children.Add(Ui.Heading(L.T("Add a mode")));
        page.Children.Add(tiles);
        return page;
    }

    private FrameworkElement ModeLine(Mode mode)
    {
        var state = _host.Boxes.State;
        var now = mode.Id == state.CurrentMode;
        var tools = new StackPanel { Orientation = Orientation.Horizontal };
        tools.Children.Add(Ui.IconButton(Icons.Pen, L.F("Rename {0}", mode.Name), () =>
        {
            if (Ui.Prompt(L.T("Mode name"), mode.Name)?.Trim() is not { Length: > 0 } name) return;
            mode.Name = name;
            _host.Boxes.Changed();
            Reload();
        }, bare: true));
        if (now)
        {
            tools.Children.Add(new TextBlock { Text = L.T("In use"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(12, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            return Ui.Line(mode.Name, tools);
        }
        tools.Children.Add(Ui.IconButton(Icons.Trash, L.F("Delete {0}", mode.Name), () =>
        {
            if (!Ui.Confirm(L.F("Delete the mode \"{0}\" and its boxes? Your files are not touched.", mode.Name))) return;
            _host.DeleteMode(mode.Id);
            Reload();
        }, bare: true));
        var change = Ui.Button(L.T("Switch"), () => _host.SwitchMode(mode.Id));
        change.Margin = new Thickness(8, 0, 0, 0);
        System.Windows.Automation.AutomationProperties.SetName(change, L.F("Switch to {0}", mode.Name));
        tools.Children.Add(change);
        return Ui.Line(mode.Name, tools);
    }
}
