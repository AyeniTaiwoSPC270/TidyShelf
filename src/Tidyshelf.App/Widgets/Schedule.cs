using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.App.Widgets;

/// <summary>A week at a time, with the reminders of the chosen day and a list of things to do.</summary>
internal sealed class ScheduleWidget(AppState state, Action changed) : Widget("schedule", L.T("Schedule"))
{
    public override Size DefaultSize => new(330, 400);

    public override void Start() => Render(DateTime.Today);

    private static bool Happens(Event e, DateTime day) => Recurrence.Next(e, day.AddTicks(-1))?.Date == day;

    private void Render(DateTime day)
    {
        var panel = new StackPanel();
        var month = Ui.Button(day.ToString("Y"), () => Render(DateTime.Today));
        month.SetResourceReference(FrameworkElement.StyleProperty, "BareButton");
        (month.FontWeight, month.FontSize, month.ToolTip, month.Margin, month.HorizontalAlignment) = (FontWeights.SemiBold, 15, L.T("Back to today"), new Thickness(0), HorizontalAlignment.Center);
        var before = Ui.IconButton(Icons.Left, L.T("Week before"), () => Render(day.AddDays(-7)), 28, 14, bare: true);
        var after = Ui.IconButton(Icons.Right, L.T("Week after"), () => Render(day.AddDays(7)), 28, 14, bare: true);
        DockPanel.SetDock(before, Dock.Left);
        DockPanel.SetDock(after, Dock.Right);
        panel.Children.Add(new DockPanel { Children = { before, after, month } });

        var format = CultureInfo.CurrentCulture.DateTimeFormat;
        var first = day.AddDays(-(((int)day.DayOfWeek - (int)format.FirstDayOfWeek + 7) % 7));
        var week = new UniformGrid { Columns = 7, Margin = new Thickness(0, 6, 0, 8) };
        for (var i = 0; i < 7; i++)
        {
            var date = first.AddDays(i);
            var busy = state.Events.Any(e => Happens(e, date));
            var cell = Ui.Button("", () => Render(date));
            cell.SetResourceReference(FrameworkElement.StyleProperty, date == day ? "PrimaryButton" : "BareButton");
            var dot = new System.Windows.Shapes.Ellipse { Width = 5, Height = 5, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) };
            if (busy) dot.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { Source = cell });
            cell.Content = Ui.Stack(
                new TextBlock { Text = format.GetShortestDayName(date.DayOfWeek), FontSize = 11, Opacity = 0.8, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = date.Day.ToString(), FontWeight = date == DateTime.Today ? FontWeights.Bold : FontWeights.Normal, HorizontalAlignment = HorizontalAlignment.Center },
                dot);
            (cell.Padding, cell.Margin, cell.HorizontalAlignment) = (new Thickness(0, 5, 0, 5), new Thickness(1), HorizontalAlignment.Stretch);
            System.Windows.Automation.AutomationProperties.SetName(cell, date.ToString("D"));
            week.Children.Add(cell);
        }
        panel.Children.Add(week);

        var today = state.Events.Where(e => Happens(e, day)).OrderBy(e => e.Start.TimeOfDay).ToList();
        foreach (var e in today)
            panel.Children.Add(Line(new TextBlock { Text = $"{e.Start:t}  {e.Title}", TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center },
                L.F("Remove {0}", e.Title), () => { state.Events.Remove(e); changed(); Render(day); }));
        if (today.Count == 0) panel.Children.Add(Ui.Hint(L.T("No reminders on this day.")));

        var title = new TextBox { Width = 176, ToolTip = L.T("What to remind you of") };
        var time = new TextBox { Width = 72, Text = "09:00", ToolTip = L.T("Time") };
        var repeat = new ComboBox { Width = 92, ItemsSource = new[] { L.T("Once"), L.T("Daily"), L.T("Weekly"), L.T("Monthly") }, SelectedIndex = 0, ToolTip = L.T("Repeat") };
        foreach (var box in new Control[] { title, time, repeat }) System.Windows.Automation.AutomationProperties.SetName(box, (string)box.ToolTip);
        panel.Children.Add(Ui.Wrap(title, time, repeat, Ui.Button(L.T("Add reminder"), () =>
        {
            if (title.Text.Trim().Length == 0 || !TimeSpan.TryParse(time.Text, out var at) || at < TimeSpan.Zero || at.TotalDays >= 1)
            {
                Ui.Error(L.T("Enter a title and a time such as 14:30."));
                return;
            }
            state.Events.Add(new Event { Title = title.Text.Trim(), Start = day + at, Repeat = (Repeat)repeat.SelectedIndex });
            changed();
            Render(day);
        })));

        var heading = Ui.Heading(L.T("To do"));
        heading.Margin = new Thickness(0, 10, 0, 2);
        panel.Children.Add(heading);
        foreach (var todo in state.Todos.ToList())
            panel.Children.Add(Line(Ui.Check(todo.Text, todo.Done, v => { todo.Done = v; changed(); }),
                L.F("Remove {0}", todo.Text), () => { state.Todos.Remove(todo); changed(); Render(day); }));
        var text = new TextBox { Width = 200, ToolTip = L.T("Something to do") };
        System.Windows.Automation.AutomationProperties.SetName(text, L.T("Something to do"));
        void AddTodo()
        {
            if (text.Text.Trim().Length == 0) return;
            state.Todos.Add(new Todo { Text = text.Text.Trim() });
            changed();
            Render(day);
        }
        text.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) AddTodo(); };
        panel.Children.Add(Ui.Row(text, Ui.IconButton(Icons.Plus, L.T("Add"), AddTodo, 32, 14)));
        View.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    }

    private static DockPanel Line(UIElement content, string removeName, Action remove)
    {
        var cross = Ui.IconButton(Icons.Close, removeName, remove, 24, 10, bare: true);
        DockPanel.SetDock(cross, Dock.Right);
        return new DockPanel { Children = { cross, content } };
    }
}
