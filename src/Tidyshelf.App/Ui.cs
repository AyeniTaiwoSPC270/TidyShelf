using System.Windows;
using System.Windows.Controls;

namespace Tidyshelf.App;

/// <summary>Small builders so that screens can be written compactly in code.</summary>
internal static class Ui
{
    /// <summary>A theme's window style does not reach classes derived from Window on its own.</summary>
    public static void Themed(Window window) => window.SetResourceReference(FrameworkElement.StyleProperty, typeof(Window));

    public static StackPanel Stack(params UIElement[] children)
    {
        var panel = new StackPanel { Margin = new Thickness(10) };
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static StackPanel Row(params UIElement[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var child in children)
        {
            if (child is FrameworkElement f) f.Margin = new Thickness(0, 0, 8, 0);
            panel.Children.Add(child);
        }
        return panel;
    }

    public static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };

    public static TextBlock Heading(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 4) };

    public static Button Button(string text, Action click)
    {
        var button = new Button { Content = text, Padding = new Thickness(16, 7, 16, 7), Margin = new Thickness(0, 3, 0, 3), HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += (_, _) => Safe(click);
        return button;
    }

    public static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
        box.Click += (_, _) => Safe(() => changed(box.IsChecked == true));
        return box;
    }

    public static StackPanel Slider(string label, double value, double min, double max, Action<double> changed)
    {
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, Width = 220 };
        slider.ValueChanged += (_, e) => Safe(() => changed(e.NewValue));
        return Row(new TextBlock { Text = label, Width = 190 }, slider);
    }

    public static StackPanel Choice<T>(string label, IEnumerable<(string Name, T Value)> options, T value, Action<T> changed)
    {
        var list = options.ToList();
        var combo = new ComboBox { Width = 220, ItemsSource = list.Select(o => o.Name).ToList() };
        combo.SelectedIndex = list.FindIndex(o => Equals(o.Value, value));
        combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) Safe(() => changed(list[combo.SelectedIndex].Value)); };
        return Row(new TextBlock { Text = label, Width = 190 }, combo);
    }

    public static StackPanel Field(string label, string value, Action<string> committed)
    {
        var box = new TextBox { Text = value, Width = 220 };
        box.LostFocus += (_, _) => { if (box.Text != value) { value = box.Text; Safe(() => committed(box.Text)); } };
        return Row(new TextBlock { Text = label, Width = 190 }, box);
    }

    /// <summary>Runs a user action and shows, rather than crashes on, an expected failure.</summary>
    public static void Safe(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or InvalidOperationException
            or ArgumentException or System.ComponentModel.Win32Exception or System.Runtime.InteropServices.COMException
            or System.Security.Cryptography.CryptographicException or NotSupportedException)
        {
            Error(L.T(e.Message));
        }
    }

    /// <summary>The self-check sets this, so an error is reported instead of waiting for a click.</summary>
    public static Action<string>? ErrorSink;

    public static void Error(string message)
    {
        if (ErrorSink != null) ErrorSink(message);
        else MessageBox.Show(message, "Tidyshelf", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static bool Confirm(string message) =>
        MessageBox.Show(message, "Tidyshelf", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public static string? Prompt(string title, string value = "", bool password = false)
    {
        var text = new TextBox { Text = value, Width = 280 };
        var secret = new PasswordBox { Width = 280 };
        Control input = password ? secret : text;
        var window = new Window
        {
            Title = title, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true,
        };
        var ok = new Button { Content = L.T("OK"), IsDefault = true, Width = 80 };
        var cancel = new Button { Content = L.T("Cancel"), IsCancel = true, Width = 80 };
        ok.Click += (_, _) => window.DialogResult = true;
        Themed(window);
        window.Content = Stack(Text(title), input, Row(ok, cancel));
        window.Loaded += (_, _) => { input.Focus(); text.SelectAll(); };
        return window.ShowDialog() == true ? (password ? secret.Password : text.Text) : null;
    }
}
