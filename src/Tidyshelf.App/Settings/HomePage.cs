using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Rules;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private UIElement HomePage()
    {
        var boxes = _host.Boxes;
        var unsorted = boxes.Unsorted;
        var tidy = boxes.IsTidy;

        var title = new TextBlock
        {
            Text = !tidy ? L.T("Tidy my desktop") : unsorted > 0 ? L.F("{0} new thing(s) to sort", unsorted) : L.T("Your desktop is tidy"),
            FontSize = 24, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
        };
        var line = Ui.Text(tidy
            ? L.T("New icons are sorted by themselves while Tidyshelf runs. When it quits, your normal desktop comes back.")
            : L.T("One click sorts your icons into Programs, Folders and Files. No file is moved, and you can undo it."));
        line.Opacity = 0.9;

        var actions = Ui.Wrap();
        void Act(Button button) { button.Margin = new Thickness(0, 10, 8, 0); actions.Children.Add(button); }
        if (!tidy || unsorted > 0) Act(Ui.Primary(tidy ? L.T("Sort them") : L.F("Tidy {0} thing(s)", unsorted), () => { boxes.Tidy(); Reload(); Activate(); }));
        if (tidy) Act(Ui.Button(L.T("Undo tidy"), () =>
        {
            if (Ui.Confirm(L.T("Remove the boxes that tidying made and show your desktop as it was? No file is touched."))) { boxes.UndoTidy(); Reload(); }
        }));
        var words = Ui.Stack(title, line, actions);
        words.VerticalAlignment = VerticalAlignment.Center;
        words.Margin = new Thickness(22, 0, 0, 0);

        var hero = new DockPanel();
        var logo = new Image { Source = Logo, Width = 96, Height = 96, VerticalAlignment = VerticalAlignment.Center };
        hero.Children.Add(logo);
        hero.Children.Add(words);
        var card = Ui.Card(hero);
        card.Padding = new Thickness(24, 22, 24, 22);
        card.SetResourceReference(Border.BackgroundProperty, "GlassFill");
        card.SetResourceReference(Border.BorderBrushProperty, "GlassRim");

        var tiles = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, -10, 8) };
        tiles.Children.Add(Ui.Tile(Icons.NewBox, L.T("New box"), L.T("Drag files into it"), () => { _host.Run("new-box"); Reload(); }));
        tiles.Children.Add(Ui.Tile(Icons.NewFolder, L.T("Folder portal"), L.T("Show a folder on the desktop"), () => { boxes.CreatePortal(); Reload(); }));
        tiles.Children.Add(Ui.Tile(Icons.Search, L.T("Search"), Options.SearchKey.Length > 0 ? Options.SearchKey : L.T("Find apps and files"), _host.ShowSearch));
        tiles.Children.Add(Ui.Tile(Icons.Eye, boxes.QuickHidden ? L.T("Show everything") : L.T("Hide everything"), L.T("Or double-click the desktop"), () => { boxes.SetQuickHidden(!boxes.QuickHidden); Reload(); }));
        tiles.Children.Add(Ui.Tile(Icons.Lock, L.T("Private box"), L.T("Files behind a password"), _host.ShowPrivateBox));
        tiles.Children.Add(Ui.Tile(Icons.Widgets, L.T("Widgets"), L.T("Clock, notes, weather"), () => Show(Icons.Widgets)));

        return Ui.Stack(
            card,
            tiles,
            Ui.Card(
                Ui.Switch(L.T("Start with Windows"), Options.StartWithWindows, SetStartup, L.T("Keeps your desktop tidy after a restart.")),
                Ui.Line(L.T("Closing this window keeps Tidyshelf running by the clock."), Ui.Button(L.T("Quit Tidyshelf"), () => Application.Current.Shutdown()))));
    }

    private void SetStartup(bool on)
    {
        Registration.StartWithWindows(on);
        Options.StartWithWindows = on;
        Apply();
    }
}
