namespace Tidyshelf.Core.Widgets;

public enum Repeat { None, Daily, Weekly, Monthly }

/// <summary>A calendar entry, in the PC's local wall-clock time.</summary>
public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public DateTime Start { get; set; }
    public Repeat Repeat { get; set; }
}

public class Todo
{
    public string Text { get; set; } = "";
    public bool Done { get; set; }
}

public static class Recurrence
{
    /// <summary>The first occurrence strictly after the given time.</summary>
    public static DateTime? Next(Event e, DateTime after, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Local;
        DateTime Occurrence(int n)
        {
            var time = e.Repeat switch
            {
                Repeat.Daily => e.Start.AddDays(n),
                Repeat.Weekly => e.Start.AddDays(7 * n),
                Repeat.Monthly => e.Start.AddMonths(n), // clamps the 31st to the month's last day
                _ => e.Start,
            };
            // A wall-clock time skipped by summer time happens an hour later that day.
            return zone.IsInvalidTime(DateTime.SpecifyKind(time, DateTimeKind.Unspecified)) ? time.AddHours(1) : time;
        }

        var days = Math.Max(0, (after - e.Start).TotalDays);
        var first = e.Repeat switch
        {
            Repeat.Daily => (int)days - 1,
            Repeat.Weekly => (int)(days / 7) - 1,
            Repeat.Monthly => (int)(days / 31) - 1,
            _ => 0,
        };
        for (var n = Math.Max(0, first); ; n++)
        {
            var time = Occurrence(n);
            if (time > after) return time;
            if (e.Repeat == Repeat.None) return null;
        }
    }

    /// <summary>Events with at least one occurrence since the last check, each listed once.</summary>
    public static IReadOnlyList<Event> Due(IEnumerable<Event> events, DateTime lastChecked, DateTime now) =>
        events.Where(e => Next(e, lastChecked) is { } next && next <= now).ToList();
}
