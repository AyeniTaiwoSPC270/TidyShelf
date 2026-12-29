using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.App.Widgets;

internal sealed class ScheduleWidget(AppState state, Action changed) : Widget("schedule", L.T("Schedule"))
{
    public override Size DefaultSize => new(320, 520);

    public override void Start() => Render(DateTime.Today);

    private void Render(DateTime day)
    {
        var panel = new StackPanel();
        var calendar = new Calendar { SelectedDate = day, DisplayDate = day };
        calendar.SelectedDatesChanged += (_, _) => { if (calendar.SelectedDate is { } d) Dispatcher.CurrentDispatcher.BeginInvoke(() => Render(d)); };
        panel.Children.Add(calendar);

        foreach (var e in state.Events.OrderBy(e => e.Start.TimeOfDay))
        {
            var next = Recurrence.Next(e, day.AddTicks(-1));
            if (next?.Date != day) continue;
            panel.Children.Add(Ui.Row(Ui.Text($"{next:t}  {e.Title}"), Ui.Button("✕", () => { state.Events.Remove(e); changed(); Render(day); })));
        }

        var title = new TextBox { Width = 150 };
        var time = new TextBox { Width = 50, Text = "09:00" };
        var repeat = new ComboBox { ItemsSource = new[] { L.T("Once"), L.T("Daily"), L.T("Weekly"), L.T("Monthly") }, SelectedIndex = 0 };
        panel.Children.Add(Ui.Row(title, time));
        panel.Children.Add(Ui.Row(repeat, Ui.Button(L.T("Add reminder"), () =>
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

        panel.Children.Add(Ui.Heading(L.T("To do")));
        foreach (var todo in state.Todos.ToList())
        {
            var check = Ui.Check(todo.Text, todo.Done, v => { todo.Done = v; changed(); });
            check.Foreground = System.Windows.Media.Brushes.White;
            panel.Children.Add(Ui.Row(check,
                Ui.Button("✕", () => { state.Todos.Remove(todo); changed(); Render(day); })));
        }
        var text = new TextBox { Width = 170 };
        panel.Children.Add(Ui.Row(text, Ui.Button(L.T("Add"), () =>
        {
            if (text.Text.Trim().Length == 0) return;
            state.Todos.Add(new Todo { Text = text.Text.Trim() });
            changed();
            Render(day);
        })));
        View.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Foreground = System.Windows.Media.Brushes.White };
    }
}

internal sealed class PomodoroWidget(PomodoroTimer timer) : Widget("pomodoro", L.T("Pomodoro"))
{
    private DispatcherTimer? _refresh;

    public override Size DefaultSize => new(240, 150);

    public override void Start()
    {
        var phase = new TextBlock();
        var left = new TextBlock { FontSize = 32 };
        View.Content = new StackPanel
        {
            Children = { phase, left, Ui.Row(Ui.Button(L.T("Start"), timer.Start), Ui.Button(L.T("Pause"), timer.Pause), Ui.Button(L.T("Reset"), timer.Reset)) },
        };
        _refresh = Every(TimeSpan.FromMilliseconds(250), () =>
        {
            phase.Text = timer.Phase == PomodoroPhase.Focus ? L.T("Focus") : L.T("Break");
            left.Text = timer.Remaining.ToString(@"mm\:ss");
        });
    }

    public override void Stop() => _refresh?.Stop();
}
