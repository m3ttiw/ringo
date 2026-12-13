using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Ringo;

// Small popup in the bottom-right corner. Not a system notification on purpose:
// it has to show up even with Do Not Disturb on.
sealed class NoticeWindow : Window
{
    readonly DispatcherTimer _autoClose = new() { Interval = TimeSpan.FromSeconds(20) };

    public NoticeWindow(string title, string body, string? actionText, Action? action)
    {
        Title = "Ringo";
        Icon = AppIcon.Window;
        SystemDecorations = SystemDecorations.None;
        Topmost = true;
        ShowActivated = false;
        ShowInTaskbar = false;
        CanResize = false;
        Width = 340;
        SizeToContent = SizeToContent.Height;
        WindowStartupLocation = WindowStartupLocation.Manual;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0),
        };

        if (actionText != null && action != null)
        {
            var primary = new Button { Content = actionText };
            primary.Classes.Add("accent");
            primary.Click += (_, _) =>
            {
                action();
                Close();
            };
            buttons.Children.Add(primary);
        }

        var ok = new Button { Content = "OK", MinWidth = 64, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Click += (_, _) => Close();
        buttons.Children.Add(ok);

        Content = new Border
        {
            BorderThickness = new Thickness(1),
            BorderBrush = new SolidColorBrush(Color.FromArgb(70, 128, 128, 128)),
            Padding = new Thickness(18, 14),
            Child = new StackPanel
            {
                Spacing = 4,
                Children =
                {
                    new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = body, TextWrapping = TextWrapping.Wrap, Opacity = 0.8 },
                    buttons,
                },
            },
        };

        PlaceInCorner(150);
        Opened += (_, _) => Dispatcher.UIThread.Post(() => PlaceInCorner(Bounds.Height), DispatcherPriority.Loaded);

        _autoClose.Tick += (_, _) => Close();
        _autoClose.Start();
        PointerEntered += (_, _) => _autoClose.Stop();
        PointerExited += (_, _) => _autoClose.Start();
        Closed += (_, _) => _autoClose.Stop();
    }

    void PlaceInCorner(double height)
    {
        var screen = Screens.Primary;
        if (screen == null)
            return;

        var area = screen.WorkingArea;
        double scale = screen.Scaling;
        int margin = (int)(12 * scale);
        Position = new PixelPoint(
            area.Right - (int)(Width * scale) - margin,
            area.Bottom - (int)(height * scale) - margin);

        if (OperatingSystem.IsWindows() && TryGetPlatformHandle() is { } handle)
            WindowsTray.RoundCorners(handle.Handle);
    }
}
