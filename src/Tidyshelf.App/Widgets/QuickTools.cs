using System.Windows;
using System.Windows.Controls;

namespace Tidyshelf.App.Widgets;

internal sealed class QuickToolsWidget(Func<IEnumerable<(string Name, Action Run)>> tools) : Widget("tools", L.T("Quick tools"))
{
    public override Size DefaultSize => new(420, 110);

    public override void Start()
    {
        var panel = new WrapPanel();
        foreach (var (name, run) in tools())
        {
            var button = Ui.Button(name, run);
            button.Margin = new Thickness(0, 0, 6, 6);
            panel.Children.Add(button);
        }
        View.Content = panel;
    }
}
