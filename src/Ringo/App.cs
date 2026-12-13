using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace Ringo;

public class App : Application
{
    TrayController? _tray;

    public override void Initialize()
    {
        Name = "Ringo";
        RequestedThemeVariant = ThemeVariant.Default;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            _tray = new TrayController(this, desktop);

        base.OnFrameworkInitializationCompleted();
    }
}
