using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Ringo;

[SupportedOSPlatform("windows")]
static partial class WindowsTray
{
    const int SM_CXSMICON = 49;
    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWCP_ROUND = 2;

    // Size of a tray icon at the taskbar's DPI (20 px at 125%, 24 px at 150%...)
    public static int IconSize()
    {
        nint taskbar = FindWindow("Shell_TrayWnd", null);
        uint dpi = taskbar != 0 ? GetDpiForWindow(taskbar) : 0;
        if (dpi == 0)
            dpi = GetDpiForSystem();

        int size = GetSystemMetricsForDpi(SM_CXSMICON, dpi);
        return size > 0 ? size : 16;
    }

    public static bool IsLightTaskbar()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
    }

    // Windows 11 puts new tray icons in the overflow flyout. Each icon has an entry under
    // NotifyIconSettings; IsPromoted=1 shows it on the taskbar. We only set it if it's missing,
    // so if the user hides the icon later we leave it hidden.
    public static bool Promote()
    {
        string? exe = Environment.ProcessPath;
        using var root = Registry.CurrentUser.OpenSubKey(@"Control Panel\NotifyIconSettings");
        if (exe == null || root == null)
            return false;

        bool found = false;
        foreach (string name in root.GetSubKeyNames())
        {
            using var key = root.OpenSubKey(name, writable: true);
            if (key?.GetValue("ExecutablePath") is not string path)
                continue;

            // stored relative to a known folder: {F1B32785-...}\Programs\Ringo\Ringo.exe
            int brace = path.StartsWith('{') ? path.IndexOf('}') : -1;
            string tail = brace >= 0 ? path[(brace + 1)..] : path;
            if (tail.Length == 0 || !exe.EndsWith(tail, StringComparison.OrdinalIgnoreCase))
                continue;

            found = true;
            if (key.GetValue("IsPromoted") == null)
                key.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
        }
        return found;
    }

    public static void RoundCorners(nint hwnd)
    {
        int preference = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string className, string? windowName);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint hwnd);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForSystem();

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
}
