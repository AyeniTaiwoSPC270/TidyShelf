using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.App.Widgets;

internal sealed class WeatherWidget(AppState state, Action changed) : Widget("weather", L.T("Weather"))
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly WeatherCache Cache = new(url => Http.GetStringAsync(url));
    private DispatcherTimer? _timer;

    public override Size DefaultSize => new(280, 220);

    public override void Start()
    {
        var place = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 15, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        var now = new TextBlock { FontSize = 46, FontWeight = FontWeights.Light, VerticalAlignment = VerticalAlignment.Center };
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
        var sky = new ContentControl { Focusable = false, Margin = new Thickness(0, 0, 14, 0), Content = Sky(2) };
        var search = new TextBox { Width = 160, ToolTip = L.T("Find city") };
        System.Windows.Automation.AutomationProperties.SetName(search, L.T("City"));
        var found = new ListBox { MaxHeight = 90, DisplayMemberPath = nameof(City.Name), Visibility = Visibility.Collapsed };
        var finder = new StackPanel { Visibility = Visibility.Collapsed };
        found.SelectionChanged += async (_, _) =>
        {
            if (found.SelectedItem is not City city) return;
            state.WeatherCity = city;
            changed();
            (found.Visibility, finder.Visibility) = (Visibility.Collapsed, Visibility.Collapsed);
            await Update();
        };

        async Task Update()
        {
            if (state.WeatherCity is not { } city)
            {
                (place.Text, now.Text, detail.Text) = (L.T("Weather"), "–", L.T("Choose your city."));
                finder.Visibility = Visibility.Visible;
                return;
            }
            place.Text = city.Name;
            var reading = await Cache.Get(city);
            now.Text = reading.Weather is { } w ? $"{w.Temperature:0}°" : "–";
            detail.Text = reading.Weather is { } d ? $"{L.T(WeatherData.Describe(d.Code))}, {L.F("wind {0:0} km/h", d.Wind)}" : "";
            if (reading.Weather is { } s) sky.Content = Sky(s.Code);
            if (reading.Offline) detail.Text += "\n" + L.T("Offline: not up to date.");
        }

        async void Search()
        {
            if (search.Text.Trim().Length < 2) return;
            try
            {
                var cities = WeatherData.ParsePlaces(await Http.GetStringAsync(WeatherData.SearchUrl(search.Text.Trim())));
                found.ItemsSource = cities;
                found.Visibility = cities.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
                if (cities.Count == 0) detail.Text = L.T("No city found.");
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { detail.Text = L.T("Offline: the search needs the internet."); }
        }

        search.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Search(); };
        finder.Children.Add(Ui.Row(search, Ui.IconButton(Icons.Search, L.T("Find city"), Search, 32, 15)));
        finder.Children.Add(found);
        var change = Ui.IconButton(Icons.Search, L.T("Change city"), () => finder.Visibility = finder.IsVisible ? Visibility.Collapsed : Visibility.Visible, 26, 13, bare: true);
        change.Margin = new Thickness(0, 0, 18, 0);
        DockPanel.SetDock(change, Dock.Right);

        View.Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new StackPanel
            {
                Children =
                {
                    new DockPanel { Children = { change, place } },
                    new StackPanel { Orientation = Orientation.Horizontal, Children = { sky, now } },
                    detail, finder,
                    new TextBlock { Text = L.T("Weather data by Open-Meteo.com (CC BY 4.0)"), FontSize = 10, Opacity = 0.7, Margin = new Thickness(0, 6, 0, 0) },
                },
            },
        };
        _timer = Every(TimeSpan.FromMinutes(5), () => _ = Update());
    }

    /// <summary>A small picture of the weather for one of the service's codes.</summary>
    private static Viewbox Sky(int code)
    {
        var canvas = new Canvas { Width = 64, Height = 56 };
        void Draw(string data, string? fill, string? stroke = null) => canvas.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(data), Fill = fill == null ? null : new SolidColorBrush(SettingsUi.BoxPreview.Parse(fill, "#FFFFFF")),
            Stroke = stroke == null ? null : new SolidColorBrush(SettingsUi.BoxPreview.Parse(stroke, "#FFFFFF")), StrokeThickness = 3.4,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
        });
        const string sun = "#FFC94A", cloud = "M18,42 A11,11 0 0 1 18,20 A15,15 0 0 1 46,18 A12,12 0 0 1 48,42 Z";
        if (code <= 1)
        {
            Draw("M32,15 A13,13 0 1 1 31.9,15 Z", sun);
            Draw("M32,3 V7 M32,49 V53 M7,28 H11 M53,28 H57 M14,10 L17,13 M47,43 L50,46 M50,10 L47,13 M17,43 L14,46", null, sun);
            return Boxed(canvas);
        }
        if (code == 2) Draw("M46,3 A11,11 0 1 1 45.9,3 Z", sun);
        Draw(cloud, code is >= 95 or 3 ? "#C5CEE6" : "#F3F6FF");
        if (code is 45 or 48) Draw("M14,48 H50 M22,54 H42", null, "#C5CEE6");
        else if (code is (>= 71 and <= 77) or 85 or 86) Draw("M20,49 V49.1 M32,52 V52.1 M44,49 V49.1", null, "#FFFFFF");
        else if (code >= 95) Draw("M35,34 L27,46 H34 L30,55", null, sun);
        else if (code >= 51) Draw("M21,47 L18,53 M33,47 L30,53 M45,47 L42,53", null, "#7FC4FF");
        return Boxed(canvas);
    }

    private static Viewbox Boxed(Canvas canvas) => new() { Width = 72, Height = 63, Child = canvas };

    public override void Stop() => _timer?.Stop();
}
