using Avalonia.Controls;

namespace Ringo;

static class AppIcon
{
    static WindowIcon? _window;

    public static WindowIcon Window => _window ??= new WindowIcon(new MemoryStream(RingIcon.App(64)));
}
