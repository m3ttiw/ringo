namespace Ringo.Tests;

public class TimerEngineTests
{
    sealed class FakeClock
    {
        public DateTime Now { get; private set; } = new(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        public void Advance(TimeSpan by) => Now += by;
    }

    readonly FakeClock _clock = new();
    readonly TimerEngine _engine;

    public TimerEngineTests()
    {
        _engine = new TimerEngine(() => _clock.Now);
    }

    static TimerConfig Simple(int minutes) => new() { Pomodoro = false, WorkMinutes = minutes };

    [Fact]
    public void Ring_fills_up_as_time_passes()
    {
        _engine.Start(Simple(10));
        Assert.Equal(0f, _engine.Fraction);

        _clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(0.5f, _engine.Fraction, 0.001f);
        Assert.Equal(300, _engine.RemainingSeconds);
    }

    [Fact]
    public void Simple_timer_ends_in_done()
    {
        _engine.Start(Simple(1));
        _clock.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal(TimerEvent.None, _engine.Tick());

        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(TimerEvent.WorkEnded, _engine.Tick());
        Assert.Equal(Phase.Done, _engine.Phase);
        Assert.Equal(1f, _engine.Fraction);
    }

    [Fact]
    public void Pause_freezes_the_remaining_time()
    {
        _engine.Start(Simple(10));
        _clock.Advance(TimeSpan.FromMinutes(2));
        _engine.TogglePause();

        _clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal(TimerEvent.None, _engine.Tick());
        Assert.Equal(8 * 60, _engine.RemainingSeconds);

        _engine.TogglePause();
        _clock.Advance(TimeSpan.FromMinutes(3));
        Assert.Equal(5 * 60, _engine.RemainingSeconds);
    }

    [Fact]
    public void Pomodoro_goes_from_work_to_timed_break_and_back()
    {
        _engine.Start(new TimerConfig { Pomodoro = true, WorkMinutes = 25, BreakTimed = true, BreakMinutes = 5 });

        _clock.Advance(TimeSpan.FromMinutes(25));
        Assert.Equal(TimerEvent.WorkEnded, _engine.Tick());
        Assert.Equal(Phase.Break, _engine.Phase);
        Assert.Equal(5 * 60, _engine.RemainingSeconds);

        _clock.Advance(TimeSpan.FromMinutes(5));
        Assert.Equal(TimerEvent.BreakEnded, _engine.Tick());
        Assert.Equal(Phase.Work, _engine.Phase);
        Assert.Equal(2, _engine.Cycle);
    }

    [Fact]
    public void Open_break_waits_until_work_is_resumed()
    {
        _engine.Start(new TimerConfig { Pomodoro = true, WorkMinutes = 25, BreakTimed = false });

        _clock.Advance(TimeSpan.FromMinutes(25));
        Assert.Equal(TimerEvent.WorkEnded, _engine.Tick());
        Assert.Equal(Phase.FreeBreak, _engine.Phase);

        _clock.Advance(TimeSpan.FromMinutes(40));
        Assert.Equal(TimerEvent.None, _engine.Tick());
        Assert.Equal(40 * 60, _engine.FreeBreakSeconds);

        _engine.NextWork();
        Assert.Equal(Phase.Work, _engine.Phase);
        Assert.Equal(2, _engine.Cycle);
        Assert.Equal(25 * 60, _engine.RemainingSeconds);
    }

    [Fact]
    public void Skipping_a_timed_break_starts_work_right_away()
    {
        _engine.Start(new TimerConfig { Pomodoro = true, WorkMinutes = 25, BreakTimed = true, BreakMinutes = 5 });
        _clock.Advance(TimeSpan.FromMinutes(25));
        _engine.Tick();

        _engine.NextWork();
        Assert.Equal(Phase.Work, _engine.Phase);
        Assert.Equal(25 * 60, _engine.RemainingSeconds);
    }

    [Fact]
    public void Stop_goes_back_to_idle()
    {
        _engine.Start(Simple(5));
        _engine.Stop();

        Assert.Equal(Phase.Idle, _engine.Phase);
        Assert.Equal(0f, _engine.Fraction);
        Assert.Equal(TimerEvent.None, _engine.Tick());
    }
}
