using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Tidyshelf.App.SettingsUi;

internal partial class SettingsWindow
{
    private static readonly string[] Scenes = ["Midnight Bloom", "Soft Peach", "Blue Ridge", "Fern Valley", "Deep Lagoon", "Glass Ribbons", "Campus Blue"];

    /// <summary>Each card shows the real widget, running, only smaller and not clickable.</summary>
    private UIElement WidgetsTab()
    {
        var cards = new WrapPanel();
        var n = 0;
        foreach (var widget in _host.PreviewWidgets())
        {
            widget.Start();
            _whenLeaving.Add(widget.Stop);
            var size = widget.DefaultSize;
            var small = new Viewbox { Child = Widgets.WidgetWindow.Surface(widget.View, size), Stretch = Stretch.Uniform, MaxWidth = 226, MaxHeight = 142, IsHitTestVisible = false, Focusable = false };
            // Shrunk text looks better when it is not fitted to whole pixels first.
            TextOptions.SetTextFormattingMode(small, TextFormattingMode.Ideal);
            var scene = BoxPreview.Scene(small, 262, 164, Scenes[n++ % Scenes.Length]);
            System.Windows.Input.KeyboardNavigation.SetTabNavigation(scene, System.Windows.Input.KeyboardNavigationMode.None);
            var id = widget.Id;
            var card = Ui.Stack(scene, Ui.Switch(widget.Name, _host.IsEnabled(id), v => _host.SetWidget(id, v)));
            (card.Width, card.Margin) = (262, new Thickness(0, 0, 14, 14));
            cards.Children.Add(card);
        }
        return cards;
    }
}
