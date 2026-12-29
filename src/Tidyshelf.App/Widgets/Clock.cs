using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Widgets;

internal sealed class ClockWidget(AppState state, Action changed) : Widget("clock", L.T("Clock"))
{
    private DispatcherTimer? _timer;

    public override void Start()
    {
        var time = new TextBlock { FontSize = 36 };
        var date = new TextBlock();
        var zones = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var all = TimeZoneInfo.GetSystemTimeZones().ToList();
        var add = new ComboBox { ItemsSource = all.Select(z => z.DisplayName).ToList(), Margin = new Thickness(0, 8, 0, 0) };
        add.SelectionChanged += (_, _) =>
        {
            if (add.SelectedIndex < 0) return;
            var id = all[add.SelectedIndex].Id;
            if (!state.ClockZones.Contains(id)) { state.ClockZones.Add(id); changed(); }
            add.SelectedIndex = -1;
        };
        View.Content = new ScrollViewer { Content = new StackPanel { Children = { time, date, zones, new TextBlock { Text = L.T("Add a time zone") }, add } } };

        _timer = Every(TimeSpan.FromSeconds(1), () =>
        {
            var now = DateTime.Now;
            time.Text = now.ToString("T");
            date.Text = now.ToString("D");
            zones.Children.Clear();
            foreach (var id in state.ClockZones.ToList())
            {
                if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)) continue;
                var there = TimeZoneInfo.ConvertTime(DateTimeOffset.Now, zone);
                var line = new TextBlock { Text = $"{there:t}  {zone.Id}", ToolTip = L.T("Right-click to remove") };
                line.MouseRightButtonUp += (_, _) => { state.ClockZones.Remove(id); changed(); };
                zones.Children.Add(line);
            }
        });
    }

    public override void Stop() => _timer?.Stop();
}
