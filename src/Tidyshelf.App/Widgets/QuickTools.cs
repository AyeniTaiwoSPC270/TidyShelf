using System.Windows;
using System.Windows.Controls.Primitives;

namespace Tidyshelf.App.Widgets;

internal sealed class QuickToolsWidget(Func<IEnumerable<(string Icon, string Name, Action Run)>> tools) : Widget("tools", L.T("Quick tools"))
{
    public override Size DefaultSize => new(264, 148);

    public override void Start()
    {
        var grid = new UniformGrid { Columns = 4 };
        foreach (var (icon, name, run) in tools())
        {
            var button = Ui.IconButton(icon, name, run, 48, 22);
            button.Margin = new Thickness(3);
            grid.Children.Add(button);
        }
        View.Content = grid;
    }
}
