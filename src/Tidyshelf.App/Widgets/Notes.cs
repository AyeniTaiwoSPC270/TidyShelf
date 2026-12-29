using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Widgets;

internal sealed class NotesWidget(AppState state, Action changed) : Widget("notes", L.T("Sticky notes"))
{
    private static readonly string[] Colours = ["#FFF2A8", "#FFD0C2", "#CDEFD6", "#CFE4FF", "#E5D6FF"];
    private static readonly Brush Ink = new SolidColorBrush(Color.FromRgb(38, 34, 20));

    public override Size DefaultSize => new(270, 280);

    public override void Start() => Render();

    public void Add()
    {
        state.Notes.Add(new StickyNote { Color = Colours[state.Notes.Count % Colours.Length] });
        changed();
        Render();
    }

    private void Render()
    {
        var panel = new StackPanel();
        foreach (var note in state.Notes.ToList())
        {
            var text = new TextBox { Text = note.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 76, FontSize = 13, Padding = new Thickness(10, 2, 10, 8) };
            text.SetResourceReference(FrameworkElement.StyleProperty, "PlainText");
            (text.Foreground, text.CaretBrush) = (Ink, Ink);
            System.Windows.Automation.AutomationProperties.SetName(text, L.T("Note"));
            text.TextChanged += (_, _) => { note.Text = text.Text; changed(); };

            var sheet = new Border { CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 0, 8), Background = new SolidColorBrush(SettingsUi.BoxPreview.Parse(note.Color, Colours[0])) };
            var remove = Ui.IconButton(Icons.Trash, L.T("Delete note"), () =>
            {
                if (note.Text.Length > 0 && !Ui.Confirm(L.T("Delete this note?"))) return;
                state.Notes.Remove(note);
                changed();
                Render();
            }, 26, 14, bare: true);
            remove.Content = Icons.Get(Icons.Trash, 14, Ink);
            var dots = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 0, 0, 0) };
            foreach (var colour in Colours)
            {
                var dot = Ui.IconButton(Icons.Check, L.T("Note colour"), () => { note.Color = colour; changed(); Render(); }, 16);
                (dot.Content, dot.Background, dot.BorderBrush, dot.Margin) = (null, new SolidColorBrush(SettingsUi.BoxPreview.Parse(colour, Colours[0])), new SolidColorBrush(Color.FromArgb(0x70, 38, 34, 20)), new Thickness(0, 0, 4, 0));
                dots.Children.Add(dot);
            }
            var top = new DockPanel { Margin = new Thickness(0, 4, 4, 0) };
            DockPanel.SetDock(remove, Dock.Right);
            top.Children.Add(remove);
            top.Children.Add(dots);
            sheet.Child = Ui.Stack(top, text);
            panel.Children.Add(sheet);
        }
        var add = Ui.Button(L.T("New note"), Add);
        add.HorizontalAlignment = HorizontalAlignment.Stretch;
        panel.Children.Add(add);
        View.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
