using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using static Ringo.Lang;

namespace Ringo;

sealed class NewTimerWindow : Window
{
    readonly RadioButton _simple = new() { Content = "Timer", GroupName = "mode" };
    readonly RadioButton _pomodoro = new() { Content = "Pomodoro", GroupName = "mode" };
    readonly NumericUpDown _work = MinutesBox(600);
    readonly NumericUpDown _break = MinutesBox(120);
    readonly CheckBox _timedBreak = new() { Content = L("Timed break", "Pausa a tempo"), VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _workLabel = new() { VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _hint = new() { TextWrapping = TextWrapping.Wrap, Opacity = 0.7, FontSize = 12, MaxWidth = 340 };

    public event Action<TimerConfig>? Confirmed;

    public NewTimerWindow(TimerConfig current)
    {
        Title = L("New timer", "Nuovo timer");
        Icon = AppIcon.Window;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _simple.IsChecked = !current.Pomodoro;
        _pomodoro.IsChecked = current.Pomodoro;
        _work.Value = Math.Clamp(current.WorkMinutes, 1, 600);
        _break.Value = Math.Clamp(current.BreakMinutes, 1, 120);
        _timedBreak.IsChecked = current.BreakTimed;

        _pomodoro.IsCheckedChanged += (_, _) => UpdateState();
        _timedBreak.IsCheckedChanged += (_, _) => UpdateState();

        var presets = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 6, 0, 0) };
        foreach (int minutes in new[] { 5, 15, 25, 45, 60 })
        {
            var preset = new Button { Content = minutes.ToString(), MinWidth = 42, HorizontalContentAlignment = HorizontalAlignment.Center };
            preset.Click += (_, _) => _work.Value = minutes;
            presets.Children.Add(preset);
        }

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,Auto,Auto"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
        };
        Place(grid, _workLabel, 0, 0);
        Place(grid, _work, 0, 1);
        Place(grid, MinLabel(), 0, 2);
        Place(grid, presets, 1, 1, span: 2);
        var breakMin = MinLabel();
        Place(grid, _timedBreak, 2, 0);
        Place(grid, _break, 2, 1);
        Place(grid, breakMin, 2, 2);
        _timedBreak.Margin = new Thickness(0, 16, 16, 0);
        _break.Margin = new Thickness(0, 16, 0, 0);
        breakMin.Margin = new Thickness(8, 16, 0, 0);
        _workLabel.Margin = new Thickness(0, 0, 16, 0);

        var start = new Button { Content = L("Start", "Avvia"), IsDefault = true, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center };
        start.Classes.Add("accent");
        start.Click += (_, _) =>
        {
            Confirmed?.Invoke(Read());
            Close();
        };

        var cancel = new Button { Content = L("Cancel", "Annulla"), IsCancel = true, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center };
        cancel.Click += (_, _) => Close();

        Content = new StackPanel
        {
            Margin = new Thickness(24, 20),
            Spacing = 16,
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 20, Children = { _simple, _pomodoro } },
                grid,
                _hint,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 4, 0, 0),
                    Children = { cancel, start },
                },
            },
        };

        Opened += (_, _) => _work.Focus();
        UpdateState();
    }

    TimerConfig Read() => new()
    {
        Pomodoro = _pomodoro.IsChecked == true,
        WorkMinutes = (int)(_work.Value ?? 25),
        BreakTimed = _timedBreak.IsChecked == true,
        BreakMinutes = (int)(_break.Value ?? 5),
    };

    void UpdateState()
    {
        bool pomodoro = _pomodoro.IsChecked == true;
        bool timed = _timedBreak.IsChecked == true;

        _workLabel.Text = pomodoro ? L("Work", "Lavoro") : L("Duration", "Durata");
        _timedBreak.IsEnabled = pomodoro;
        _break.IsEnabled = pomodoro && timed;

        if (!pomodoro)
            _hint.Text = L("When time is up the ring turns yellow and you get a notice.",
                           "Allo scadere l'anello diventa giallo e ricevi un avviso.");
        else if (timed)
            _hint.Text = L("When the break is over, work starts again by itself.",
                           "Finita la pausa, il lavoro riparte da solo.");
        else
            _hint.Text = L("Without a timed break, the break lasts until you click the ring or choose \"Back to work\".",
                           "Senza pausa a tempo, la pausa dura finché non clicchi l'anello o scegli «Riprendi lavoro».");
    }

    static NumericUpDown MinutesBox(int max) => new()
    {
        Minimum = 1,
        Maximum = max,
        Increment = 1,
        FormatString = "0",
        Width = 130,
        ClipValueToMinMax = true,
    };

    static TextBlock MinLabel() => new() { Text = "min", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), Opacity = 0.8 };

    static void Place(Grid grid, Control control, int row, int column, int span = 1)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        Grid.SetColumnSpan(control, span);
        grid.Children.Add(control);
    }
}
