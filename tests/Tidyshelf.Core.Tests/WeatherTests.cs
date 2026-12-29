using Tidyshelf.Core.Widgets;

namespace Tidyshelf.Core.Tests;

public class WeatherTests
{
    private const string Forecast = """
        {"latitude":6.5,"longitude":3.375,"current_units":{"temperature_2m":"°C"},
         "current":{"time":"2026-01-01T12:00","temperature_2m":31.4,"weather_code":2,"wind_speed_10m":11.2}}
        """;

    private const string Places = """{"results":[{"name":"Lagos","country":"Nigeria","latitude":6.45407,"longitude":3.39467}]}""";

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void Parses_a_saved_forecast_and_city_search()
    {
        Assert.Equal(new Weather(31.4, 2, 11.2), WeatherData.ParseForecast(Forecast));
        Assert.Equal("Partly cloudy", WeatherData.Describe(2));
        var city = Assert.Single(WeatherData.ParsePlaces(Places));
        Assert.Equal(("Lagos, Nigeria", 6.45407), (city.Name, city.Latitude));
        Assert.Empty(WeatherData.ParsePlaces("{}"));
        Assert.Null(WeatherData.ParseForecast("<html>"));
    }

    [Fact]
    public async Task Caches_for_30_minutes()
    {
        var clock = new Clock();
        var calls = 0;
        var cache = new WeatherCache(_ => { calls++; return Task.FromResult(Forecast); }, clock);
        var city = new City("x", 1, 2);
        await cache.Get(city);
        clock.Now = clock.Now.AddMinutes(29);
        await cache.Get(city);
        Assert.Equal(1, calls);
        clock.Now = clock.Now.AddMinutes(2);
        await cache.Get(city);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Offline_shows_the_last_reading_marked_stale_or_nothing()
    {
        var clock = new Clock();
        var online = false;
        var cache = new WeatherCache(_ => online ? Task.FromResult(Forecast) : Task.FromException<string>(new HttpRequestException()), clock);
        var city = new City("x", 1, 2);
        Assert.Null((await cache.Get(city)).Weather);

        online = true;
        await cache.Get(city);
        online = false;
        clock.Now = clock.Now.AddHours(1);
        var reading = await cache.Get(city);
        Assert.True(reading.Offline);
        Assert.Equal(31.4, reading.Weather!.Temperature);
    }
}
