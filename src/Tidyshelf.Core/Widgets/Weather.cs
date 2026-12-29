using System.Globalization;
using System.Text.Json;

namespace Tidyshelf.Core.Widgets;

public record City(string Name, double Latitude, double Longitude);

public record Weather(double Temperature, int Code, double Wind);

public record Reading(Weather? Weather, bool Offline);

/// <summary>Open-Meteo addresses and answers. No key or account is needed.</summary>
public static class WeatherData
{
    public static string ForecastUrl(City city) => string.Create(CultureInfo.InvariantCulture,
        $"https://api.open-meteo.com/v1/forecast?latitude={city.Latitude}&longitude={city.Longitude}&current=temperature_2m,weather_code,wind_speed_10m");

    public static string SearchUrl(string name) =>
        "https://geocoding-api.open-meteo.com/v1/search?count=8&name=" + Uri.EscapeDataString(name);

    public static Weather? ParseForecast(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var current = document.RootElement.GetProperty("current");
            return new(current.GetProperty("temperature_2m").GetDouble(), current.GetProperty("weather_code").GetInt32(), current.GetProperty("wind_speed_10m").GetDouble());
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { return null; }
    }

    public static IReadOnlyList<City> ParsePlaces(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("results", out var results)) return [];
            return results.EnumerateArray().Select(r => new City(
                r.GetProperty("name").GetString() + (r.TryGetProperty("country", out var c) ? ", " + c.GetString() : ""),
                r.GetProperty("latitude").GetDouble(), r.GetProperty("longitude").GetDouble())).ToList();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException) { return []; }
    }

    public static string Describe(int code) => code switch
    {
        0 => "Clear", 1 => "Mainly clear", 2 => "Partly cloudy", 3 => "Overcast", 45 or 48 => "Fog",
        >= 51 and <= 57 => "Drizzle", >= 61 and <= 67 => "Rain", >= 71 and <= 77 => "Snow",
        >= 80 and <= 82 => "Showers", 85 or 86 => "Snow showers", >= 95 => "Thunderstorm", _ => "Unknown",
    };
}

public class WeatherCache(Func<string, Task<string>> fetch, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private (City City, Weather Weather, DateTimeOffset At)? _last;

    public async Task<Reading> Get(City city)
    {
        var now = _clock.GetUtcNow();
        if (_last is { } l && l.City == city && now - l.At < TimeSpan.FromMinutes(30)) return new(l.Weather, false);
        try
        {
            if (WeatherData.ParseForecast(await fetch(WeatherData.ForecastUrl(city))) is { } weather)
            {
                _last = (city, weather, now);
                return new(weather, false);
            }
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { }
        return new(_last is { } old && old.City == city ? old.Weather : null, true);
    }
}
