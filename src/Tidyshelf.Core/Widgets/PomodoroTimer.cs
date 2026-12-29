namespace Tidyshelf.Core.Widgets;

public enum PomodoroPhase { Focus, Break }

public class PomodoroTimer(TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private DateTimeOffset _end;
    private TimeSpan _left = Length(PomodoroPhase.Focus);

    public PomodoroPhase Phase { get; private set; }
    public bool Running { get; private set; }

    public TimeSpan Remaining => !Running ? _left : TimeSpan.FromTicks(Math.Max(0, (_end - _clock.GetUtcNow()).Ticks));

    private static TimeSpan Length(PomodoroPhase phase) => TimeSpan.FromMinutes(phase == PomodoroPhase.Focus ? 25 : 5);

    public void Start()
    {
        if (Running) return;
        _end = _clock.GetUtcNow() + _left;
        Running = true;
    }

    public void Pause()
    {
        _left = Remaining;
        Running = false;
    }

    public void Reset()
    {
        Running = false;
        Phase = PomodoroPhase.Focus;
        _left = Length(Phase);
    }

    /// <summary>Returns true when a phase has just ended; the next one starts from now.</summary>
    public bool Tick()
    {
        if (!Running || Remaining > TimeSpan.Zero) return false;
        Phase = Phase == PomodoroPhase.Focus ? PomodoroPhase.Break : PomodoroPhase.Focus;
        _end = _clock.GetUtcNow() + Length(Phase);
        return true;
    }
}
