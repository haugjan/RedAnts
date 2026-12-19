using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

// The picture the hall measures with. It carries a ruler on every edge, marked corners, a circle
// and the two diagonals: whatever the wall cuts away or stretches shows up at once, and the
// numbers along the edges say where the visible area ends.
internal static class LedTestPattern
{
    const int Fine = 50, Marked = 100, Strong = 500;

    static readonly SKColor Ground = new(0x10, 0x16, 0x1C);
    static readonly SKColor FineLine = new(0x26, 0x31, 0x3D);
    static readonly SKColor MarkedLine = new(0x3E, 0x51, 0x63);
    static readonly SKColor StrongLine = new(0x6C, 0x87, 0xA2);
    static readonly SKColor Edge = SKColors.White;
    static readonly SKColor Corner = new(0xD7, 0x26, 0x2F);
    static readonly SKColor Ink = new(0xE8, 0xDE, 0xBB);

    public static byte[] Png(LedTest test)
    {
        using var bitmap = Bitmap(test);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    public static NdiFrame Frame(LedTest test)
    {
        using var bitmap = Bitmap(test);
        return Stills.FromBgra(bitmap.Bytes, bitmap.Width, bitmap.Height);
    }

    public static SKBitmap Bitmap(LedTest wanted)
    {
        var test = wanted.Sane();
        using var content = Content(test);
        return test.Band ? Packed(content, LedTest.Slices) : OnSignal(test, content);
    }

    static SKBitmap Blank(int width, int height)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);
        return bitmap;
    }

    // The lit rectangle, drawn in its own size so the rulers count from its own corner.
    static SKBitmap Content(LedTest test)
    {
        var w = test.ContentWidth;
        var h = test.ContentHeight;
        var bitmap = Blank(w, h);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(Ground);

        using var typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
                             ?? SKTypeface.Default;
        var unit = Math.Max(10f, Math.Min(w, h) / 24f);
        using var label = new SKFont(typeface, unit);
        using var big = new SKFont(typeface, unit * 1.8f);
        using var line = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 1 };
        using var ink = new SKPaint { IsAntialias = true, Color = Ink };
        using var mark = new SKPaint { IsAntialias = true, Color = Corner };

        var arm = Math.Max(unit * 2f, 24f);
        var clear = arm * .4f + label.MeasureText($"{w},{h}") + unit * .8f;

        Grid(canvas, line, w, h);
        Shape(canvas, w, h, unit);
        Rulers(canvas, label, ink, w, h, unit, clear);
        Corners(canvas, label, mark, w, h, unit, arm);

        var middle = h / 2f - unit;
        canvas.DrawText($"{w} × {h}", w / 2f, middle, SKTextAlign.Center, big, ink);
        canvas.DrawText(test.Band ? "Bande" : "Wand", w / 2f, middle + unit * 2.2f, SKTextAlign.Center, label, ink);

        using var border = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = Edge };
        canvas.DrawRect(1, 1, w - 2, h - 2, border);
        canvas.Flush();
        return bitmap;
    }

    static void Grid(SKCanvas canvas, SKPaint line, int w, int h)
    {
        for (var x = 0; x <= w; x += Fine)
        {
            line.Color = x % Strong == 0 ? StrongLine : x % Marked == 0 ? MarkedLine : FineLine;
            canvas.DrawLine(x + .5f, 0, x + .5f, h, line);
        }
        for (var y = 0; y <= h; y += Fine)
        {
            line.Color = y % Strong == 0 ? StrongLine : y % Marked == 0 ? MarkedLine : FineLine;
            canvas.DrawLine(0, y + .5f, w, y + .5f, line);
        }
    }

    // A circle that only stays round while the picture is not stretched, plus the diagonals.
    static void Shape(SKCanvas canvas, int w, int h, float unit)
    {
        using var thin = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = MarkedLine };
        canvas.DrawLine(0, 0, w, h, thin);
        canvas.DrawLine(w, 0, 0, h, thin);
        var radius = Math.Min(w, h) / 2f - unit;
        if (radius > unit) canvas.DrawCircle(w / 2f, h / 2f, radius, thin);
    }

    // Numbers along all four edges: the last one still visible on the wall is the measurement.
    // Close to a corner they are left out, so they never sit on the corner's own label.
    static void Rulers(SKCanvas canvas, SKFont font, SKPaint ink, int w, int h, float unit, float clear)
    {
        var inset = unit * .5f;
        var down = unit * 4f;
        for (var x = Marked; x < w; x += Marked)
        {
            if (x < clear || x > w - clear) continue;
            canvas.DrawText(x.ToString(), x, inset + unit, SKTextAlign.Center, font, ink);
            canvas.DrawText(x.ToString(), x, h - inset, SKTextAlign.Center, font, ink);
        }
        for (var y = Marked; y < h; y += Marked)
        {
            if (y < down || y > h - down) continue;
            canvas.DrawText(y.ToString(), inset, y + unit * .35f, SKTextAlign.Left, font, ink);
            canvas.DrawText(y.ToString(), w - inset, y + unit * .35f, SKTextAlign.Right, font, ink);
        }
    }

    // Each corner wears its own coordinates, so a missing corner names the side that is cut.
    static void Corners(SKCanvas canvas, SKFont font, SKPaint mark, int w, int h, float unit, float arm)
    {
        using var thick = new SKPaint { IsAntialias = false, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = Corner };
        foreach (var (x, y, dx, dy, align) in new[]
        {
            (0f, 0f, 1f, 1f, SKTextAlign.Left),
            ((float)w, 0f, -1f, 1f, SKTextAlign.Right),
            (0f, (float)h, 1f, -1f, SKTextAlign.Left),
            ((float)w, (float)h, -1f, -1f, SKTextAlign.Right),
        })
        {
            var cx = x + dx * 3;
            var cy = y + dy * 3;
            canvas.DrawLine(cx, cy, cx + dx * arm, cy, thick);
            canvas.DrawLine(cx, cy, cx, cy + dy * arm, thick);
            var text = $"{(dx > 0 ? 0 : w)},{(dy > 0 ? 0 : h)}";
            // Below the top ruler, above the bottom one, so the two never share a line.
            var text_y = dy > 0 ? y + unit * 2.9f : y - unit * 1.9f;
            canvas.DrawText(text, x + dx * (arm * .4f), text_y, align, font, mark);
        }
    }

    // The wall gets the content laid onto the signal, the rest stays black.
    static SKBitmap OnSignal(LedTest test, SKBitmap content)
    {
        var bitmap = Blank(test.SignalWidth, test.SignalHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.DrawBitmap(content, test.Left, test.Top);
        canvas.Flush();
        return bitmap;
    }

    // Every strip carries its number, so the order on the real band is easy to check.
    static SKBitmap Packed(SKBitmap content, int slices)
    {
        var bitmap = BandStrips.Pack(content, slices);
        var height = content.Height;
        using var canvas = new SKCanvas(bitmap);
        using var typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyleWeight.Black, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
                             ?? SKTypeface.Default;
        using var font = new SKFont(typeface, Math.Max(16f, height * .6f));
        using var ink = new SKPaint { IsAntialias = true, Color = Corner };
        for (var i = 0; i < slices; i++)
            canvas.DrawText((i + 1).ToString(), bitmap.Width - 8, i * height + height * .8f, SKTextAlign.Right, font, ink);
        canvas.Flush();
        return bitmap;
    }
}
