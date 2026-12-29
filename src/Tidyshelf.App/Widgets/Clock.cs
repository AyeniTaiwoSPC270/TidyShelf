using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Widgets;

internal sealed class ClockWidget(AppState state, Action changed) : Widget("clock", L.T("Clock"))
{
    private DispatcherTimer? _timer;

    public override Size DefaultSize => new(300, 160);

    public override void Start()
    {
        var time = new TextBlock { FontSize = 58, FontWeight = FontWeights.Light, LineHeight = 62, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        var date = new TextBlock { FontSize = 15 };
        var zones = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };

        var all = TimeZoneInfo.GetSystemTimeZones().ToList();
        var list = new ListBox { ItemsSource = all.Select(z => z.DisplayName).ToList(), Width = 320, Height = 260 };
        var picker = new Popup { Child = list, StaysOpen = false, Placement = PlacementMode.Bottom, AllowsTransparency = true };
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            var id = all[list.SelectedIndex].Id;
            if (!state.ClockZones.Contains(id)) { state.ClockZones.Add(id); changed(); }
            list.SelectedIndex = -1;
            picker.IsOpen = false;
        };
        var add = Ui.IconButton(Icons.Plus, L.T("Add a time zone"), () => picker.IsOpen = true, 26, 13, bare: true);
        picker.PlacementTarget = add;
        var line = new DockPanel();
        DockPanel.SetDock(add, Dock.Right);
        line.Children.Add(add);
        line.Children.Add(date);
        date.VerticalAlignment = VerticalAlignment.Center;

        View.Content = new ScrollViewer { Content = new StackPanel { Children = { time, line, zones, picker } }, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

        _timer = Every(TimeSpan.FromSeconds(1), () =>
        {
            var now = DateTime.Now;
            time.Text = now.ToString("t");
            date.Text = now.ToString("D");
            zones.Children.Clear();
            foreach (var id in state.ClockZones.ToList())
            {
                if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone)) continue;
                var there = TimeZoneInfo.ConvertTime(DateTimeOffset.Now, zone);
                var hour = new TextBlock { Text = there.ToString("t"), FontWeight = FontWeights.SemiBold };
                DockPanel.SetDock(hour, Dock.Right);
                var row = new DockPanel { Background = Brushes.Transparent, ToolTip = L.T("Right-click to remove"), Margin = new Thickness(0, 2, 0, 2), Children = { hour, new TextBlock { Text = zone.Id, TextTrimming = TextTrimming.CharacterEllipsis } } };
                row.MouseRightButtonUp += (_, _) => { state.ClockZones.Remove(id); changed(); };
                zones.Children.Add(row);
            }
        });
    }

    public override void Stop() => _timer?.Stop();
}
