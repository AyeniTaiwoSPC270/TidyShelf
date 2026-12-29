using Tidyshelf.Core.Widgets;

namespace Tidyshelf.Core.Tests;

public class PomodoroTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public void Pass(int minutes) => Now = Now.AddMinutes(minutes);
    }

    private readonly Clock _clock = new();

    [Fact]
    public void Goes_from_focus_to_break_and_back()
    {
        var timer = new PomodoroTimer(_clock);
        timer.Start();
        _clock.Pass(24);
        Assert.False(timer.Tick());
        Assert.Equal(TimeSpan.FromMinutes(1), timer.Remaining);
        _clock.Pass(1);
        Assert.True(timer.Tick());
        Assert.Equal((PomodoroPhase.Break, TimeSpan.FromMinutes(5)), (timer.Phase, timer.Remaining));
        _clock.Pass(5);
        Assert.True(timer.Tick());
        Assert.Equal(PomodoroPhase.Focus, timer.Phase);
    }

    [Fact]
    public void Pause_holds_the_time_and_reset_returns_to_focus()
    {
        var timer = new PomodoroTimer(_clock);
        timer.Start();
        _clock.Pass(10);
        timer.Pause();
        _clock.Pass(100);
        timer.Tick();
        Assert.Equal(TimeSpan.FromMinutes(15), timer.Remaining);
        timer.Reset();
        Assert.Equal((false, TimeSpan.FromMinutes(25)), (timer.Running, timer.Remaining));
    }

    [Fact]
    public void A_long_sleep_ends_only_the_current_phase()
    {
        var timer = new PomodoroTimer(_clock);
        timer.Start();
        _clock.Pass(600);
        Assert.True(timer.Tick());
        Assert.Equal((PomodoroPhase.Break, TimeSpan.FromMinutes(5)), (timer.Phase, timer.Remaining));
    }
}
