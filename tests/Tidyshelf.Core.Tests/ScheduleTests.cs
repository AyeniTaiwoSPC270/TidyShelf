using Tidyshelf.Core.Widgets;

namespace Tidyshelf.Core.Tests;

public class ScheduleTests
{
    private static Event At(DateTime start, Repeat repeat) => new() { Title = "e", Start = start, Repeat = repeat };

    [Fact]
    public void Daily_and_weekly()
    {
        var start = new DateTime(2026, 1, 5, 9, 0, 0);
        Assert.Equal(new DateTime(2026, 1, 8, 9, 0, 0), Recurrence.Next(At(start, Repeat.Daily), new DateTime(2026, 1, 7, 9, 0, 0)));
        Assert.Equal(new DateTime(2026, 1, 12, 9, 0, 0), Recurrence.Next(At(start, Repeat.Weekly), start));
        Assert.Equal(start, Recurrence.Next(At(start, Repeat.Weekly), start.AddDays(-30)));
    }

    [Fact]
    public void One_off_events_do_not_repeat() =>
        Assert.Null(Recurrence.Next(At(new DateTime(2026, 1, 1), Repeat.None), new DateTime(2026, 1, 1)));

    [Fact]
    public void Monthly_on_the_31st_uses_the_last_day_and_comes_back()
    {
        var e = At(new DateTime(2026, 1, 31, 8, 0, 0), Repeat.Monthly);
        var february = Recurrence.Next(e, e.Start)!.Value;
        Assert.Equal(new DateTime(2026, 2, 28, 8, 0, 0), february);
        Assert.Equal(new DateTime(2026, 3, 31, 8, 0, 0), Recurrence.Next(e, february));
    }

    [Fact]
    public void A_time_skipped_by_summer_time_moves_forward_and_later_days_keep_the_wall_clock()
    {
        var rule = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(DateTime.MinValue.Date, DateTime.MaxValue.Date, TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 2, 0, 0), 3, 29),
            TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 3, 0, 0), 10, 25));
        var zone = TimeZoneInfo.CreateCustomTimeZone("t", TimeSpan.Zero, "t", "t", "t", [rule]);
        var e = At(new DateTime(2026, 3, 28, 2, 30, 0), Repeat.Daily);
        var skipped = Recurrence.Next(e, e.Start, zone)!.Value;
        Assert.Equal(new DateTime(2026, 3, 29, 3, 30, 0), skipped);
        Assert.Equal(new DateTime(2026, 3, 30, 2, 30, 0), Recurrence.Next(e, skipped, zone));
    }

    [Fact]
    public void Reminders_missed_while_asleep_fire_once()
    {
        var e = At(new DateTime(2026, 1, 1, 9, 0, 0), Repeat.Daily);
        var due = Recurrence.Due([e], new DateTime(2026, 1, 1, 8, 0, 0), new DateTime(2026, 1, 9, 12, 0, 0));
        Assert.Same(e, Assert.Single(due));
        Assert.Empty(Recurrence.Due([e], new DateTime(2026, 1, 9, 12, 0, 0), new DateTime(2026, 1, 9, 13, 0, 0)));
    }
}
