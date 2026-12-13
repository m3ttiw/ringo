using Microsoft.Win32;

namespace Ringo;

static class Autostart
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Ringo";

    public static bool IsEnabled
    {
        get
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                    return key?.GetValue(Name) is string;
                }
                return File.Exists(DesktopFile);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    public static void Set(bool enabled)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using var key = Registry.CurrentUser.CreateSubKey(RunKey);
                if (enabled)
                    key.SetValue(Name, $"\"{Environment.ProcessPath}\"");
                else
                    key.DeleteValue(Name, throwOnMissingValue: false);
            }
            else if (enabled)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(DesktopFile)!);
                File.WriteAllText(DesktopFile,
                    "[Desktop Entry]\n" +
                    "Type=Application\n" +
                    "Name=Ringo\n" +
                    $"Exec={LinuxCommand()}\n" +
                    "Icon=ringo\n" +
                    "Terminal=false\n" +
                    "X-GNOME-Autostart-enabled=true\n");
            }
            else
            {
                File.Delete(DesktopFile);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    static string DesktopFile
    {
        get
        {
            string? config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrEmpty(config))
                config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            return Path.Combine(config, "autostart", "ringo.desktop");
        }
    }

    // distro packages ship a /usr/bin/ringo wrapper, the tarball doesn't
    static string LinuxCommand() =>
        File.Exists("/usr/bin/ringo") ? "ringo" : $"\"{Environment.ProcessPath}\"";
}
