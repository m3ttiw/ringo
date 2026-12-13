using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Threading;
using static Ringo.Lang;

namespace Ringo;

sealed class TrayController
{
    readonly Application _app;
    readonly IClassicDesktopStyleApplicationLifetime _desktop;
    readonly TrayIcon _tray = new();
    readonly NativeMenu _menu = new();
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly TimerEngine _engine = new();
    readonly Settings _settings = Settings.Load();

    NativeMenuItem _status = new();
    string _iconKey = "";
    string _menuKey = "";
    string _statusText = "";
    bool _lightPanel;
    bool _autostart;
    int _ticks;
    NewTimerWindow? _dialog;
    NoticeWindow? _notice;

    public TrayController(Application app, IClassicDesktopStyleApplicationLifetime desktop)
    {
        _app = app;
        _desktop = desktop;
        _lightPanel = IsLightPanel();
        _autostart = Autostart.IsEnabled;

        _tray.Menu = _menu;
        _tray.Clicked += (_, _) => OnClicked();
        TrayIcon.SetIcons(app, new TrayIcons { _tray });

        Refresh(force: true);
        _tray.IsVisible = true;

        _timer.Tick += (_, _) => OnTick();
        _timer.Start();
    }

    void OnTick()
    {
        _ticks++;

        var ev = _engine.Tick();
        if (ev != TimerEvent.None)
            Announce(ev);

        // every ~5 s: follow theme changes, and on Windows pull the icon out of the overflow area once
        if (_ticks % 20 == 0)
        {
            _lightPanel = IsLightPanel();
            if (OperatingSystem.IsWindows() && !_settings.TrayPromoted && _ticks <= 400 && WindowsTray.Promote())
            {
                _settings.TrayPromoted = true;
                _settings.Save();
            }
        }

        Refresh(force: false);
    }

    void Refresh(bool force)
    {
        var (fraction, yellow, mark) = Look();
        int size = OperatingSystem.IsWindows() ? WindowsTray.IconSize() : 64;

        // ~2 degree steps are plenty for a 16-24 px ring
        string iconKey = $"{size}|{(int)Math.Round(fraction * 180)}|{yellow}|{mark}|{_lightPanel}";
        if (force || iconKey != _iconKey)
        {
            _iconKey = iconKey;
            _tray.Icon = new WindowIcon(new MemoryStream(RingIcon.Tray(size, fraction, yellow, mark, _lightPanel)));
        }

        string status = StatusText();
        if (force || status != _statusText)
        {
            _statusText = status;
            _tray.ToolTipText = _engine.Phase == Phase.Idle ? "Ringo · " + status : status;
            _status.Header = status;
        }

        string menuKey = $"{_engine.Phase}|{_engine.Paused}|{_settings.Sound}|{_autostart}|{_settings.Last.Describe()}";
        if (force || menuKey != _menuKey)
        {
            _menuKey = menuKey;
            BuildMenu();
        }
    }

    (float Fraction, bool Yellow, RingMark Mark) Look() => _engine.Phase switch
    {
        Phase.Work or Phase.Break => (
            _engine.Fraction,
            _engine.RemainingSeconds <= 60,
            _engine.Paused ? RingMark.Pause : _engine.Phase == Phase.Break ? RingMark.Dot : RingMark.None),
        Phase.FreeBreak => (0f, false, RingMark.Dot),
        Phase.Done => (1f, true, RingMark.None),
        _ => (0f, false, RingMark.None),
    };

    string StatusText()
    {
        string left = Clock(_engine.RemainingSeconds);
        string paused = _engine.Paused ? L(" (paused)", " (in pausa)") : "";

        return _engine.Phase switch
        {
            Phase.Work when _engine.Config.Pomodoro =>
                L($"Pomodoro #{_engine.Cycle} · work · {left} left", $"Pomodoro #{_engine.Cycle} · lavoro · {left} rimanenti") + paused,
            Phase.Work => L($"Timer · {left} left", $"Timer · {left} rimanenti") + paused,
            Phase.Break => L($"Break · {left} left", $"Pausa · {left} rimanenti") + paused,
            Phase.FreeBreak => L($"Open break · {Clock(_engine.FreeBreakSeconds)}", $"Pausa libera · da {Clock(_engine.FreeBreakSeconds)}"),
            Phase.Done => L("Time's up", "Tempo scaduto"),
            _ => L("no timer running", "nessun timer attivo"),
        };
    }

    static string Clock(int seconds)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, seconds));
        return t.TotalHours >= 1
            ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}"
            : $"{t.Minutes}:{t.Seconds:00}";
    }

    void BuildMenu()
    {
        _menu.Items.Clear();

        _status = new NativeMenuItem(_statusText) { IsEnabled = false };
        _menu.Add(_status);
        _menu.Add(new NativeMenuItemSeparator());

        switch (_engine.Phase)
        {
            case Phase.Work or Phase.Break:
                _menu.Add(Item(_engine.Paused ? L("Resume", "Riprendi") : L("Pause", "Pausa"), TogglePause));
                if (_engine.Phase == Phase.Break)
                    _menu.Add(Item(L("Skip break", "Salta pausa"), NextWork));
                _menu.Add(Item("Stop", Stop));
                break;

            case Phase.FreeBreak:
                _menu.Add(Item(L($"Back to work ({_engine.Config.WorkMinutes} min)", $"Riprendi lavoro ({_engine.Config.WorkMinutes} min)"), NextWork));
                _menu.Add(Item("Stop", Stop));
                break;

            case Phase.Done:
                _menu.Add(Item(L("Start again: ", "Riavvia: ") + _settings.Last.Describe(), StartLast));
                _menu.Add(Item("Stop", Stop));
                break;

            default:
                _menu.Add(Item(L("Start ", "Avvia ") + _settings.Last.Describe(), StartLast));
                break;
        }

        _menu.Add(new NativeMenuItemSeparator());
        _menu.Add(Item(L("New timer…", "Nuovo timer…"), OpenNewTimer));
        _menu.Add(new NativeMenuItemSeparator());
        _menu.Add(Check(OperatingSystem.IsWindows() ? L("Start with Windows", "Avvia con Windows") : L("Start at login", "Avvia all'accesso"),
            _autostart, ToggleAutostart));
        _menu.Add(Check(L("Sound", "Suono"), _settings.Sound, ToggleSound));
        _menu.Add(new NativeMenuItemSeparator());
        _menu.Add(Item(L("Quit", "Esci"), Quit));
    }

    static NativeMenuItem Item(string header, Action action)
    {
        var item = new NativeMenuItem(header);
        item.Click += (_, _) => action();
        return item;
    }

    static NativeMenuItem Check(string header, bool isChecked, Action action)
    {
        var item = Item(header, action);
        item.ToggleType = NativeMenuItemToggleType.CheckBox;
        item.IsChecked = isChecked;
        return item;
    }

    // Left click: pause/resume while running, back to work from an open break, otherwise a new timer.
    void OnClicked()
    {
        switch (_engine.Phase)
        {
            case Phase.Work or Phase.Break:
                TogglePause();
                break;
            case Phase.FreeBreak:
                NextWork();
                break;
            default:
                OpenNewTimer();
                break;
        }
    }

    void TogglePause()
    {
        _engine.TogglePause();
        Refresh(force: true);
    }

    void NextWork()
    {
        _engine.NextWork();
        CloseNotice();
        Refresh(force: true);
    }

    void Stop()
    {
        _engine.Stop();
        CloseNotice();
        Refresh(force: true);
    }

    void StartLast() => Start(_settings.Last);

    void Start(TimerConfig config)
    {
        _engine.Start(config);
        CloseNotice();
        Refresh(force: true);
    }

    void OpenNewTimer()
    {
        if (_dialog != null)
        {
            _dialog.Activate();
            return;
        }

        _dialog = new NewTimerWindow(_settings.Last);
        _dialog.Confirmed += config =>
        {
            _settings.Last = config;
            _settings.Save();
            Start(config);
        };
        _dialog.Closed += (_, _) => _dialog = null;
        _dialog.Show();
        _dialog.Activate();
    }

    void ToggleAutostart()
    {
        Autostart.Set(!_autostart);
        _autostart = Autostart.IsEnabled;
        Refresh(force: true);
    }

    void ToggleSound()
    {
        _settings.Sound = !_settings.Sound;
        _settings.Save();
        Refresh(force: true);
    }

    void Announce(TimerEvent ev)
    {
        var config = _engine.Config;
        string title, body;
        string? actionText = null;
        Action? action = null;

        if (ev == TimerEvent.BreakEnded)
        {
            title = L("Back to work", "Si riparte");
            body = $"Pomodoro #{_engine.Cycle} · {config.WorkMinutes} min";
        }
        else if (!config.Pomodoro)
        {
            title = L("Time's up", "Tempo scaduto");
            body = L($"Your {config.WorkMinutes} min timer is done.", $"Il timer di {config.WorkMinutes} min è finito.");
            actionText = L("Start again", "Riavvia");
            action = StartLast;
        }
        else if (config.BreakTimed)
        {
            title = L($"Break · {config.BreakMinutes} min", $"Pausa · {config.BreakMinutes} min");
            body = L("Step away for a bit, work starts again by itself.", "Stacca un attimo, il lavoro riparte da solo.");
            actionText = L("Skip break", "Salta pausa");
            action = NextWork;
        }
        else
        {
            title = L("Break time", "Tempo di pausa");
            body = L("Take your time. Click the ring when you want to get back to work.",
                     "Prenditi il tuo tempo. Clicca l'anello quando vuoi riprendere.");
            actionText = L("Back to work", "Riprendi lavoro");
            action = NextWork;
        }

        if (_settings.Sound)
            Sound.Play(workEnded: ev == TimerEvent.WorkEnded);

        CloseNotice();
        var notice = new NoticeWindow(title, body, actionText, action);
        notice.Closed += (_, _) =>
        {
            if (_notice == notice)
                _notice = null;
        };
        _notice = notice;
        notice.Show();
    }

    void CloseNotice()
    {
        var notice = _notice;
        _notice = null;
        notice?.Close();
    }

    bool IsLightPanel() =>
        OperatingSystem.IsWindows()
            ? WindowsTray.IsLightTaskbar()
            : _app.ActualThemeVariant == ThemeVariant.Light;

    void Quit()
    {
        _timer.Stop();
        _dialog?.Close();
        CloseNotice();
        _tray.IsVisible = false;
        _tray.Dispose();
        _desktop.Shutdown();
    }
}
