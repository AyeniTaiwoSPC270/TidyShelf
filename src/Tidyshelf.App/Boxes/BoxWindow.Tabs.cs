using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

internal partial class BoxWindow
{
    private void RenderTitle()
    {
        _title.Children.Clear();
        _title.Children.Add(Label(_active.Title, _manager.Settings.Style.TitleSize));
    }

    private void OnTitleDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
        Commit(resized: false);
    }

    private void AddTabEntries(ItemCollection items, Box box) { }

    public bool TitleContains(Point point) => false;
}
