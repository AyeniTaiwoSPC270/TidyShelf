using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Widgets;

internal sealed class NotesWidget(AppState state, Action changed) : Widget("notes", L.T("Sticky notes"))
{
    public override Size DefaultSize => new(260, 300);

    public override void Start() => Render();

    public void Add()
    {
        state.Notes.Add(new StickyNote());
        changed();
        Render();
    }

    private void Render()
    {
        var panel = new StackPanel();
        panel.Children.Add(Ui.Button(L.T("New note"), Add));
        foreach (var note in state.Notes.ToList())
        {
            var text = new TextBox
            {
                Text = note.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 60,
                Background = (Brush)new BrushConverter().ConvertFromString(note.Color)!,
            };
            text.TextChanged += (_, _) => { note.Text = text.Text; changed(); };
            var remove = Ui.Button(L.T("Delete note"), () =>
            {
                if (note.Text.Length > 0 && !Ui.Confirm(L.T("Delete this note?"))) return;
                state.Notes.Remove(note);
                changed();
                Render();
            });
            panel.Children.Add(new StackPanel { Margin = new Thickness(0, 6, 0, 0), Children = { text, remove } });
        }
        View.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }
}
