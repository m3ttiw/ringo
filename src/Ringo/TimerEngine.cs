using static Ringo.Lang;

namespace Ringo;

enum Phase { Idle, Work, Break, FreeBreak, Done }

enum TimerEvent { None, WorkEnded, BreakEnded }

sealed class TimerConfig
{
    public bool Pomodoro { get; set; } = true;
    public int WorkMinutes { get; set; } = 25;
    public bool BreakTimed { get; set; } = true;
    public int BreakMinutes { get; set; } = 5;

    public TimerConfig Clone() => (TimerConfig)MemberwiseClone();

    public string Describe()
    {
        if (!Pomodoro)
            return $"timer {WorkMinutes} min";
        if (BreakTimed)
            return $"Pomodoro {WorkMinutes} + {BreakMinutes} min";
        return L($"Pomodoro {WorkMinutes} min, open break", $"Pomodoro {WorkMinutes} min, pausa libera");
    }
}

// Times are taken from the wall clock, so sleeping or a busy UI thread never makes the timer drift.
sealed class TimerEngine
{
    readonly Func<DateTime> _now;
    TimeSpan _duration;
    DateTime _end;
    TimeSpan _pausedRemaining;
    DateTime _freeBreakStart;

    public TimerEngine(Func<DateTime>? clock = null)
    {
        _now = clock ?? (() => DateTime.UtcNow);
    }

    public Phase Phase { get; private set; } = Phase.Idle;
    public bool Paused { get; private set; }
    public TimerConfig Config { get; private set; } = new();
    public int Cycle { get; private set; }

    bool Counting => Phase is Phase.Work or Phase.Break;

    public TimeSpan Remaining
    {
        get
        {
            if (!Counting) return TimeSpan.Zero;
            if (Paused) return _pausedRemaining;
            var left = _end - _now();
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public int RemainingSeconds => (int)Math.Ceiling(Remaining.TotalSeconds);

    public int FreeBreakSeconds => Phase == Phase.FreeBreak ? (int)(_now() - _freeBreakStart).TotalSeconds : 0;

    // 0 when a phase starts, 1 when it ends.
    public float Fraction
    {
        get
        {
            if (Phase == Phase.Done) return 1f;
            if (!Counting || _duration <= TimeSpan.Zero) return 0f;
            return (float)Math.Clamp(1 - Remaining / _duration, 0, 1);
        }
    }

    public void Start(TimerConfig config)
    {
        Config = config.Clone();
        Cycle = 1;
        Begin(Phase.Work, TimeSpan.FromMinutes(Config.WorkMinutes));
    }

    public void TogglePause()
    {
        if (!Counting) return;

        if (Paused)
        {
            _end = _now() + _pausedRemaining;
            Paused = false;
        }
        else
        {
            _pausedRemaining = Remaining;
            Paused = true;
        }
    }

    public void Stop()
    {
        Phase = Phase.Idle;
        Paused = false;
    }

    public void NextWork()
    {
        if (Phase is not (Phase.Break or Phase.FreeBreak)) return;
        Cycle++;
        Begin(Phase.Work, TimeSpan.FromMinutes(Config.WorkMinutes));
    }

    public TimerEvent Tick()
    {
        if (!Counting || Paused || _now() < _end)
            return TimerEvent.None;

        if (Phase == Phase.Break)
        {
            Cycle++;
            Begin(Phase.Work, TimeSpan.FromMinutes(Config.WorkMinutes));
            return TimerEvent.BreakEnded;
        }

        if (!Config.Pomodoro)
        {
            Phase = Phase.Done;
        }
        else if (Config.BreakTimed)
        {
            Begin(Phase.Break, TimeSpan.FromMinutes(Config.BreakMinutes));
        }
        else
        {
            Phase = Phase.FreeBreak;
            _freeBreakStart = _now();
        }
        return TimerEvent.WorkEnded;
    }

    void Begin(Phase phase, TimeSpan duration)
    {
        Phase = phase;
        Paused = false;
        _duration = duration;
        _end = _now() + duration;
    }
}
