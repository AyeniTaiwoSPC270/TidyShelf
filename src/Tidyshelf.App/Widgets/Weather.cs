using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tidyshelf.Core.Model;
using Tidyshelf.Core.Widgets;

namespace Tidyshelf.App.Widgets;

internal sealed class WeatherWidget(AppState state, Action changed) : Widget("weather", L.T("Weather"))
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly WeatherCache Cache = new(url => Http.GetStringAsync(url));
    private DispatcherTimer? _timer;

    public override Size DefaultSize => new(260, 220);

    public override void Start()
    {
        var place = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        var now = new TextBlock { FontSize = 30 };
        var detail = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var search = new TextBox { Width = 150 };
        var found = new ListBox { MaxHeight = 90, DisplayMemberPath = nameof(City.Name), Visibility = Visibility.Collapsed };
        found.SelectionChanged += async (_, _) =>
        {
            if (found.SelectedItem is not City city) return;
            state.WeatherCity = city;
            changed();
            found.Visibility = Visibility.Collapsed;
            await Update();
        };

        async Task Update()
        {
            if (state.WeatherCity is not { } city) { place.Text = L.T("Choose a city below."); return; }
            place.Text = city.Name;
            var reading = await Cache.Get(city);
            now.Text = reading.Weather is { } w ? $"{w.Temperature:0}°C" : "–";
            detail.Text = reading.Weather is { } d ? $"{L.T(WeatherData.Describe(d.Code))}, {L.F("wind {0:0} km/h", d.Wind)}" : "";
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

        View.Content = new StackPanel
        {
            Children =
            {
                place, now, detail, Ui.Row(search, Ui.Button(L.T("Find city"), Search)), found,
                new TextBlock { Text = L.T("Weather data by Open-Meteo.com (CC BY 4.0)"), FontSize = 10, Opacity = 0.7 },
            },
        };
        _timer = Every(TimeSpan.FromMinutes(5), () => _ = Update());
    }

    public override void Stop() => _timer?.Stop();
}
