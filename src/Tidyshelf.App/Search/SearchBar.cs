using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Tidyshelf.App.Interop;
using Tidyshelf.Core.Search;

namespace Tidyshelf.App.Search;

internal sealed class SearchBar : Window
{
    private readonly TextBox _text = new() { FontSize = 20, Padding = new Thickness(6) };
    private readonly ListBox _results = new() { MaxHeight = 420, DisplayMemberPath = nameof(SearchHit.Name) };
    private SearchIndex _index = new([]);
    private bool _closing;

    public SearchBar(Func<IEnumerable<string>> boxed, IReadOnlyList<string> folders)
    {
        Title = L.T("Search");
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Topmost = true;
        Width = 560;
        SizeToContent = SizeToContent.Height;
        var screen = Shell.Screens()[0];
        Left = screen.X + (screen.W - Width) / 2;
        Top = screen.Y + screen.H / 5;
        Content = Ui.Stack(_text, _results);

        var known = boxed().ToList();
        Loaded += async (_, _) =>
        {
            Activate();
            _text.Focus();
            // Folders can be large, so they are read away from the interface thread.
            var more = await Task.Run(() => Collect(folders).ToList());
            _index = new SearchIndex(known.Concat(more));
            Update();
        };
        _text.TextChanged += (_, _) => Update();
        PreviewKeyDown += OnKey;
        _results.MouseDoubleClick += (_, _) => OpenSelected();
        Closing += (_, _) => _closing = true;
        Deactivated += (_, _) => { if (!_closing) Close(); };
    }

    private void Update()
    {
        _results.ItemsSource = _index.Query(_text.Text);
        if (_results.Items.Count > 0) _results.SelectedIndex = 0;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var count = _results.Items.Count;
        switch (e.Key)
        {
            case Key.Escape: Close(); break;
            case Key.Enter: OpenSelected(); break;
            case Key.Down when count > 0: _results.SelectedIndex = (_results.SelectedIndex + 1) % count; break;
            case Key.Up when count > 0: _results.SelectedIndex = (_results.SelectedIndex + count - 1) % count; break;
            default: return;
        }
        _results.ScrollIntoView(_results.SelectedItem);
        e.Handled = true;
    }

    private void OpenSelected()
    {
        if (_results.SelectedItem is not SearchHit hit) return;
        Close();
        Ui.Safe(() => Shell.Open(hit.Path));
    }

    /// <summary>Desktop, Start menu and chosen folders.</summary>
    private static IEnumerable<string> Collect(IReadOnlyList<string> chosen)
    {
        Environment.SpecialFolder[] shortcuts =
        [
            Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
            Environment.SpecialFolder.StartMenu, Environment.SpecialFolder.CommonStartMenu,
        ];
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 6 };
        return shortcuts.Select(Environment.GetFolderPath).Concat(chosen)
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*", options).Take(20000))
            .Where(p => !p.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase));
    }
}
