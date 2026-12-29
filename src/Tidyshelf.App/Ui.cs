using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Tidyshelf.App;

/// <summary>Small builders so that screens can be written compactly in code.</summary>
internal static class Ui
{
    private const double ControlWidth = 240;

    private static readonly Brush CardRim = Frozen(0x80, 255, 255, 255);

    private static SolidColorBrush Frozen(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    public static StackPanel Stack(params UIElement[] children)
    {
        var panel = new StackPanel();
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    public static StackPanel Row(params UIElement[] children)
    {
        var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 4) };
        foreach (var child in children)
        {
            if (child is FrameworkElement f)
            {
                f.Margin = new Thickness(0, 0, 8, 0);
                f.VerticalAlignment = VerticalAlignment.Center;
            }
            panel.Children.Add(child);
        }
        return panel;
    }

    /// <summary>Like a row, but it continues on the next line when there is no room.</summary>
    public static WrapPanel Wrap(params UIElement[] children)
    {
        var panel = new WrapPanel();
        foreach (var child in children)
        {
            if (child is FrameworkElement f) f.Margin = new Thickness(0, 4, 8, 4);
            panel.Children.Add(child);
        }
        return panel;
    }

    public static TextBlock Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) };

    public static TextBlock Hint(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 12, Opacity = 0.75, Margin = new Thickness(0, 2, 0, 4) };

    public static TextBlock Heading(string text) => new() { Text = text, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, 0, 0, 8) };

    /// <summary>A clear pane of glass with settings on it.</summary>
    public static Grid Card(params UIElement[] children) => Pane(Stack(children), null);

    /// <summary>A pane of coloured glass, for the one thing on a page that matters most.</summary>
    public static Grid ColourCard(UIElement child, string brush) => Pane(child, (Brush)Application.Current.Resources[brush]);

    private static Grid Pane(UIElement child, Brush? colour)
    {
        var face = new Border { Child = child, CornerRadius = new CornerRadius(22), Padding = new Thickness(20, 14, 20, 14), BorderThickness = new Thickness(1.4), Background = colour };
        face.SetResourceReference(Border.BorderBrushProperty, "GlassRim");
        if (colour == null) face.SetResourceReference(Border.BackgroundProperty, "CardFill");
        return new Grid { VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 8, 30), Children = { GlassBrushes.Shadow(22, colour), GlassBrushes.Spill(), face } };
    }

    public static StackPanel Section(string title, params UIElement[] children) => Stack(Heading(title), Card(children));

    public static Button Button(string text, Action click) => Styled(text, click, "GlassButton");

    public static Button Primary(string text, Action click) => Styled(text, click, "PrimaryButton");

    private static Button Styled(object content, Action click, string style)
    {
        var button = new Button { Content = content, Margin = new Thickness(0, 4, 0, 4), HorizontalAlignment = HorizontalAlignment.Left };
        button.SetResourceReference(FrameworkElement.StyleProperty, style);
        button.Click += (_, _) => Safe(click);
        return button;
    }

    public static Button IconButton(string icon, string name, Action click, double size = 34, double iconSize = 16, bool bare = false)
    {
        var button = Styled(Icons.Get(icon, iconSize), click, bare ? "BareButton" : "GlassButton");
        (button.Width, button.Height, button.MinHeight, button.Padding, button.Margin) = (size, size, 0, new Thickness(0), new Thickness(0));
        button.ToolTip = name;
        AutomationProperties.SetName(button, name);
        return button;
    }

    /// <summary>A button with an icon above or before its name.</summary>
    public static Button Tile(string icon, string title, string? line, Action click, string style = "ClearButton")
    {
        var mark = Icons.Get(icon, 22, style == "ClearButton" ? null : Brushes.White);
        mark.HorizontalAlignment = HorizontalAlignment.Left;
        mark.Margin = new Thickness(0, 0, 0, 8);
        var words = Stack(mark, new TextBlock { Text = title, FontWeight = FontWeights.SemiBold });
        if (line != null) words.Children.Add(new TextBlock { Text = line, FontSize = 12, FontWeight = FontWeights.Normal, Opacity = style == "ClearButton" ? 0.75 : 0.95, TextWrapping = TextWrapping.Wrap });
        var tile = Styled(words, click, style);
        (tile.Padding, tile.HorizontalContentAlignment, tile.HorizontalAlignment) = (new Thickness(16, 12, 12, 12), HorizontalAlignment.Left, HorizontalAlignment.Stretch);
        tile.Margin = new Thickness(0, 0, 18, 20);
        AutomationProperties.SetName(tile, title);
        return tile;
    }

    /// <summary>A name on the left, optionally with a plain line under it, and a control on the right.</summary>
    public static FrameworkElement Line(string label, FrameworkElement control, string? hint = null)
    {
        var words = Stack(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap });
        if (hint != null) words.Children.Add(new TextBlock { Text = hint, FontSize = 12, Opacity = 0.75, TextWrapping = TextWrapping.Wrap });
        words.VerticalAlignment = VerticalAlignment.Center;
        words.Margin = new Thickness(0, 0, 16, 0);
        control.VerticalAlignment = VerticalAlignment.Center;
        control.Margin = new Thickness(0);
        if (AutomationProperties.GetName(control).Length == 0) AutomationProperties.SetName(control, label);
        var row = new DockPanel { MinHeight = 34, Margin = new Thickness(0, 5, 0, 5) };
        DockPanel.SetDock(control, Dock.Right);
        row.Children.Add(control);
        row.Children.Add(words);
        return row;
    }

    public static FrameworkElement Switch(string text, bool value, Action<bool> changed, string? hint = null)
    {
        var toggle = new CheckBox { IsChecked = value };
        toggle.SetResourceReference(FrameworkElement.StyleProperty, "Switch");
        toggle.Click += (_, _) => Safe(() => changed(toggle.IsChecked == true));
        var line = Line(text, toggle, hint);
        // The words belong to the switch, so they work it too.
        line.MouseLeftButtonUp += (_, e) =>
        {
            if (e.Handled || toggle.IsMouseOver) return;
            toggle.IsChecked = toggle.IsChecked != true;
            Safe(() => changed(toggle.IsChecked == true));
        };
        line.Cursor = Cursors.Hand;
        ((Panel)line).Background = Brushes.Transparent;
        return line;
    }

    public static CheckBox Check(string text, bool value, Action<bool> changed)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 4, 0, 4) };
        box.Click += (_, _) => Safe(() => changed(box.IsChecked == true));
        return box;
    }

    public static FrameworkElement Slider(string label, double value, double min, double max, Action<double> changed, Func<double, string>? show = null)
    {
        show ??= v => $"{v:P0}";
        var slider = new Slider { Minimum = min, Maximum = max, Value = value, Width = ControlWidth - 56, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(slider, label);
        var number = new TextBlock { Text = show(value), Width = 48, Margin = new Thickness(8, 0, 0, 0), TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        slider.ValueChanged += (_, e) => { number.Text = show(e.NewValue); Safe(() => changed(e.NewValue)); };
        return Line(label, new StackPanel { Orientation = Orientation.Horizontal, Children = { slider, number } });
    }

    public static FrameworkElement Choice<T>(string label, IEnumerable<(string Name, T Value)> options, T value, Action<T> changed)
    {
        var list = options.ToList();
        var combo = new ComboBox { Width = ControlWidth, ItemsSource = list.Select(o => o.Name).ToList() };
        combo.SelectedIndex = list.FindIndex(o => Equals(o.Value, value));
        combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) Safe(() => changed(list[combo.SelectedIndex].Value)); };
        return Line(label, combo);
    }

    /// <summary>The same as a choice, but every option is shown as a small picture.</summary>
    public static WrapPanel Pictures<T>(IEnumerable<(string Name, T Value, UIElement Picture)> options, T value, Action<T> changed)
    {
        var panel = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        var group = Guid.NewGuid().ToString();
        foreach (var (name, option, picture) in options)
        {
            var frame = new Border { Child = picture, BorderThickness = new Thickness(2.5), CornerRadius = new CornerRadius(14), Padding = new Thickness(3) };
            var mark = Icons.Get(Icons.Check, 13, null, 3);
            mark.Margin = new Thickness(0, 0, 5, 0);
            var label = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0), Children = { mark, new TextBlock { Text = name, FontSize = 13 } } };
            var button = new RadioButton { GroupName = group, IsChecked = Equals(option, value), Content = Stack(frame, label), Cursor = Cursors.Hand, Margin = new Thickness(0, 0, 14, 10), Template = Bare() };
            AutomationProperties.SetName(button, name);
            void Mark()
            {
                var on = button.IsChecked == true;
                if (on || button.IsKeyboardFocused) frame.SetResourceReference(Border.BorderBrushProperty, "AccentInk");
                else frame.BorderBrush = CardRim;
                mark.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
            }
            button.Checked += (_, _) => { Mark(); Safe(() => changed(option)); };
            button.Unchecked += (_, _) => Mark();
            button.GotKeyboardFocus += (_, _) => Mark();
            button.LostKeyboardFocus += (_, _) => Mark();
            Mark();
            panel.Children.Add(button);
        }
        return panel;
    }

    private static ControlTemplate Bare() => new(typeof(RadioButton)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) };

    public static FrameworkElement Field(string label, string value, Action<string> committed)
    {
        var box = new TextBox { Text = value, Width = ControlWidth };
        void Commit() { if (box.Text != value) { value = box.Text; Safe(() => committed(box.Text)); } }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Commit(); };
        return Line(label, box);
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
        else new Dialog(message, null, L.T("OK"), null).ShowDialog();
    }

    public static bool Confirm(string message) => new Dialog(message, null, L.T("Yes"), L.T("No")).ShowDialog() == true;

    public static string? Prompt(string title, string value = "", bool password = false)
    {
        var text = new TextBox { Text = value };
        var secret = new PasswordBox();
        var window = new Dialog(title, password ? secret : text, L.T("OK"), L.T("Cancel"));
        window.Loaded += (_, _) => text.SelectAll();
        return window.ShowDialog() == true ? (password ? secret.Password : text.Text) : null;
    }

    private sealed class Dialog : GlassWindow
    {
        public Dialog(string message, Control? input, string yes, string? no) : base("Tidyshelf")
        {
            Width = 430;
            SizeToContent = SizeToContent.Height;
            Topmost = true;
            ShowInTaskbar = false;
            var ok = Primary(yes, () => DialogResult = true);
            ok.IsDefault = true;
            var buttons = Row(ok);
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            buttons.Margin = new Thickness(0, 16, 0, 0);
            // For a yes-or-no question Enter must not agree by accident.
            if (no != null)
            {
                var cancel = Button(no, () => DialogResult = false);
                cancel.IsCancel = true;
                cancel.Margin = new Thickness(0, 0, 8, 0);
                buttons.Children.Insert(0, cancel);
                if (input == null) (ok.IsDefault, cancel.IsDefault) = (false, true);
            }
            else ok.IsCancel = true;
            var body = Stack(Text(message));
            if (input != null)
            {
                input.Margin = new Thickness(0, 8, 0, 0);
                AutomationProperties.SetName(input, message);
                body.Children.Add(input);
            }
            body.Children.Add(buttons);
            body.Margin = new Thickness(22, 4, 22, 22);
            Body = body;
            Loaded += (_, _) => { Activate(); input?.Focus(); };
        }
    }
}
