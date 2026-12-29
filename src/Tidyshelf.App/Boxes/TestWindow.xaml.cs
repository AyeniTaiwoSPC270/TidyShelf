using System.Windows;
using System.Windows.Input;
using Tidyshelf.App.Interop;

namespace Tidyshelf.App.Boxes;

/// <summary>The Task 2 gate, run with <c>Tidyshelf.App.exe --desktop-test</c>.</summary>
public partial class TestWindow : Window
{
    private bool _hidden;

    public TestWindow()
    {
        InitializeComponent();
        AllowDrop = true;
        Drop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
                Status.Text = "Received: " + string.Join(", ", files.Select(System.IO.Path.GetFileName));
        };
        DesktopHost.Attach(this);
        Closed += (_, _) => { if (_hidden) DesktopIcons.SetVisible(true); };
    }

    private void OnDrag(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnToggleIcons(object sender, RoutedEventArgs e)
    {
        _hidden = !_hidden;
        DesktopIcons.SetVisible(!_hidden);
        Status.Text = _hidden ? "Icons hidden." : "Icons shown.";
    }

    private void OnQuit(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}
