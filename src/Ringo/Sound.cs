using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Ringo;

static partial class Sound
{
    const uint SND_ASYNC = 0x0001;
    const uint SND_FILENAME = 0x00020000;

    public static void Play(bool workEnded)
    {
        if (OperatingSystem.IsWindows())
        {
            string file = workEnded ? "Windows Notify Calendar.wav" : "Windows Notify Messaging.wav";
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Media", file);
            PlaySound(path, 0, SND_ASYNC | SND_FILENAME);
            return;
        }

        string name = workEnded ? "complete" : "message";
        string sound = $"/usr/share/sounds/freedesktop/stereo/{name}.oga";
        if (File.Exists(sound) && (Run("pw-play", sound) || Run("paplay", sound)))
            return;
        Run("canberra-gtk-play", "-i", name);
    }

    static bool Run(string program, params string[] args)
    {
        try
        {
            var info = new ProcessStartInfo(program) { UseShellExecute = false };
            foreach (var arg in args)
                info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            return process != null;
        }
        catch (Win32Exception)
        {
            return false; // not installed
        }
    }

    [LibraryImport("winmm.dll", EntryPoint = "PlaySoundW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PlaySound(string sound, nint module, uint flags);
}
