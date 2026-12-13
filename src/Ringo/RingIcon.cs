using SkiaSharp;

namespace Ringo;

enum RingMark { None, Pause, Dot }

static class RingIcon
{
    static readonly SKColor Blue = new(0x3A, 0x8D, 0xFF);
    static readonly SKColor BlueOnLight = new(0x1F, 0x6F, 0xE5);
    static readonly SKColor Yellow = new(0xFF, 0xC9, 0x3C);
    static readonly SKColor YellowOnLight = new(0xE0, 0x9B, 0x00);

    public static byte[] Tray(int size, float fraction, bool yellow, RingMark mark, bool lightPanel)
    {
        var arc = yellow
            ? (lightPanel ? YellowOnLight : Yellow)
            : (lightPanel ? BlueOnLight : Blue);
        var track = lightPanel ? new SKColor(0, 0, 0, 64) : new SKColor(255, 255, 255, 72);
        var ink = lightPanel ? new SKColor(25, 25, 25, 235) : new SKColor(255, 255, 255, 245);
        return Render(size, fraction, arc, track, mark, ink);
    }

    // Grey track so the app icon reads on both light and dark backgrounds.
    public static byte[] App(int size) =>
        Render(size, 0.7f, Blue, new SKColor(128, 128, 128, 120), RingMark.None, SKColors.White);

    public static byte[] Render(int size, float fraction, SKColor arc, SKColor track, RingMark mark, SKColor ink)
    {
        using var surface = SKSurface.Create(new SKImageInfo(size, size, SKColorType.Bgra8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        float stroke = Math.Max(2f, size * 0.15f);
        float inset = size * 0.05f + stroke / 2;
        var rect = new SKRect(inset, inset, size - inset, size - inset);
        fraction = Math.Clamp(fraction, 0f, 1f);

        using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = stroke, Color = track };
        canvas.DrawOval(rect, line);

        if (fraction > 0.004f)
        {
            line.Color = arc;
            if (fraction >= 0.999f)
            {
                canvas.DrawOval(rect, line);
            }
            else
            {
                line.StrokeCap = SKStrokeCap.Round;
                using var path = new SKPath();
                path.AddArc(rect, -90, 360 * fraction);
                canvas.DrawPath(path, line);
            }
        }

        using var fill = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = ink };
        switch (mark)
        {
            case RingMark.Pause:
                // whole pixels, otherwise the bars go blurry at 16-24 px
                fill.IsAntialias = false;
                int w = Math.Max(2, (int)Math.Round(size * 0.1));
                int h = Math.Max(5, (int)Math.Round(size * 0.32));
                int gap = Math.Max(2, (int)Math.Round(size * 0.1));
                int x = (size - 2 * w - gap) / 2;
                int y = (size - h) / 2;
                canvas.DrawRect(x, y, w, h, fill);
                canvas.DrawRect(x + w + gap, y, w, h, fill);
                break;

            case RingMark.Dot:
                canvas.DrawCircle(size / 2f, size / 2f, Math.Max(2f, size * 0.13f), fill);
                break;
        }

        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
