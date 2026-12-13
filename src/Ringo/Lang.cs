using System.Runtime.InteropServices;

namespace Ringo;

// English by default, Italian when the system says so. RINGO_LANG=it|en overrides.
static partial class Lang
{
    public static readonly bool Italian = Detect();

    public static string L(string english, string italian) => Italian ? italian : english;

    static bool Detect()
    {
        string? forced = Environment.GetEnvironmentVariable("RINGO_LANG");
        if (!string.IsNullOrEmpty(forced))
            return forced.StartsWith("it", StringComparison.OrdinalIgnoreCase);

        if (OperatingSystem.IsWindows())
            return (GetUserDefaultUILanguage() & 0x3FF) == 0x10; // LANG_ITALIAN

        foreach (var name in new[] { "LC_ALL", "LC_MESSAGES", "LANG" })
        {
            string? value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrEmpty(value))
                return value.StartsWith("it", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    [LibraryImport("kernel32.dll")]
    private static partial ushort GetUserDefaultUILanguage();
}
