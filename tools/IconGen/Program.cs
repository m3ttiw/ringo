using Ringo;
using SkiaSharp;

string root = FindRepoRoot();

int[] sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256];
WriteIco(Path.Combine(root, "src/Ringo/Assets/ringo.ico"), sizes);
Directory.CreateDirectory(Path.Combine(root, "packaging/linux"));
File.WriteAllBytes(Path.Combine(root, "packaging/linux/ringo.png"), RingIcon.App(256));
WriteStates(Path.Combine(root, "docs/states.png"));

Console.WriteLine("Icons written.");

static string FindRepoRoot()
{
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Ringo.slnx")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Run this from inside the repository.");
}

// ICO with PNG-compressed entries (fine on Vista and later)
static void WriteIco(string path, int[] sizes)
{
    var images = sizes.Select(RingIcon.App).ToArray();
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);

    using var writer = new BinaryWriter(File.Create(path));
    writer.Write((short)0);
    writer.Write((short)1);
    writer.Write((short)sizes.Length);

    int offset = 6 + 16 * sizes.Length;
    for (int i = 0; i < sizes.Length; i++)
    {
        byte side = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
        writer.Write(side);
        writer.Write(side);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((short)1);
        writer.Write((short)32);
        writer.Write(images[i].Length);
        writer.Write(offset);
        offset += images[i].Length;
    }

    foreach (var image in images)
        writer.Write(image);
}

// Strip used in the README: every icon state, on a dark and a light taskbar.
static void WriteStates(string path)
{
    (float Fraction, bool Yellow, RingMark Mark)[] states =
    [
        (0f, false, RingMark.None),
        (0.35f, false, RingMark.None),
        (0.97f, true, RingMark.None),
        (0.55f, false, RingMark.Pause),
        (0.4f, false, RingMark.Dot),
        (0f, false, RingMark.Dot),
        (1f, true, RingMark.None),
    ];

    const int icon = 48, cell = 80;
    var bitmap = new SKBitmap(cell * states.Length, cell * 2);
    using (var canvas = new SKCanvas(bitmap))
    {
        foreach (var (row, light) in new[] { (0, false), (1, true) })
        {
            using var bg = new SKPaint { Color = light ? new SKColor(0xF3, 0xF3, 0xF3) : new SKColor(0x1C, 0x1C, 0x1C) };
            canvas.DrawRect(0, row * cell, bitmap.Width, cell, bg);

            for (int i = 0; i < states.Length; i++)
            {
                var (fraction, yellow, mark) = states[i];
                using var png = SKBitmap.Decode(RingIcon.Tray(icon, fraction, yellow, mark, light));
                canvas.DrawBitmap(png, i * cell + (cell - icon) / 2, row * cell + (cell - icon) / 2);
            }
        }
    }

    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
    File.WriteAllBytes(path, data.ToArray());
}
