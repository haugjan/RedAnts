using SkiaSharp;

namespace RedAnts.Show.Agent.Deck;

public static class DeckIcons
{
    public const string Tor = "ball";
    public const string Coach = "coach";
    public const string Timeout = "timeout";
    public const string Aufstellung = "aufstellung";
    public const string Spieler = "spieler";
    public const string BestPlayer = "bestplayer";
    public const string Starting6 = "starting6";
    public const string Strafe = "strafe";
    public const string Strafe2 = "strafe-2min";
    public const string Strafe22 = "strafe-2-2min";
    public const string Strafe10 = "strafe-10min";
    public const string Spieldauerstrafe = "spieldauerstrafe-karte";
    public const string Meldung = "meldungen";
    public const string Drittel = "drittel";
    public const string Resultat = "resultat";
    public const string Highlight = "highlights";
    public const string Opener = "opener";
    public const string Kommentar = "kommentar";
    public const string Schiedsrichter = "schiedsrichter";
    public const string EinblenderEin = "einblender-ein";
    public const string Werbung = "werbung";

    const int Canvas = 144;
    const int TextArea = Canvas / 2;
    const int IconArea = Canvas - TextArea;
    const int SidePad = 4;

    static readonly Dictionary<string, string?> Cache = new(StringComparer.OrdinalIgnoreCase);
    static readonly object Lock = new();

    public static string Dir => Path.Combine(AppContext.BaseDirectory, "Icons");

    public static bool Known(string icon) => File.Exists(Path.Combine(Dir, icon + ".png"));

    public static bool IsName(string name) =>
        name.Length is > 0 and <= 64 && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    public static string? NameOf(string? imageKey)
    {
        if (imageKey is not { Length: > 0 }) return null;
        var parts = imageKey.Split('|');
        return parts.Length == 3 && parts[0].Length > 0 ? parts[0] : null;
    }

    public static string Key(string icon, string label, int textColor, string top = "") =>
        top.Length > 0 ? $"{icon}|{label}|{textColor:X6}|{top}" : $"{icon}|{label}|{textColor:X6}";

    // A key with no icon name is text only: the label alone, as large as it fits.
    public static string TextKey(string label, int textColor) => Key("", label, textColor);

    public static string? FromKey(string key)
    {
        var parts = key.Split('|');
        if (parts.Length is not (3 or 4)) return null;
        if (!int.TryParse(parts[2], System.Globalization.NumberStyles.HexNumber, null, out var fg)) return null;
        if (parts.Length == 4) return Back(parts[3], parts[1]);
        return parts[0].Length == 0 ? Text(parts[1], fg) : Get(parts[0], parts[1], fg);
    }

    public static string? Text(string label, int textColor)
    {
        if (string.IsNullOrWhiteSpace(label)) return null;
        var key = TextKey(label, textColor);
        lock (Lock)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            using var surface = SKSurface.Create(new SKImageInfo(Canvas, Canvas, SKColorType.Rgba8888, SKAlphaType.Premul));
            surface.Canvas.Clear(SKColors.Transparent);
            // The whole key is text: up to four rows, from 52px down; with icons the label gets the upper half at 36px at most.
            Band(surface.Canvas, label, SidePad, Canvas - SidePad, 52f, 18f, 4, Color(textColor));
            using var snapshot = surface.Snapshot();
            using var png = snapshot.Encode(SKEncodedImageFormat.Png, 100);
            var data = Convert.ToBase64String(png.ToArray());
            Cache[key] = data;
            return data;
        }
    }

    static SKColor Color(int rgb) => new((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF));

    public static string? Back(string title, string label)
    {
        var key = $"|{label}|FFFFFF|{title}";
        lock (Lock)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var data = Split(title, label);
            Cache[key] = data;
            return data;
        }
    }

    static string Split(string title, string label)
    {
        const int Upper = Canvas * 2 / 3;
        using var surface = SKSurface.Create(new SKImageInfo(Canvas, Canvas, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);
        using (var black = new SKPaint { Color = new SKColor(0x11, 0x11, 0x14), IsAntialias = false })
            canvas.DrawRect(new SKRect(0, 0, Canvas, Upper), black);
        using (var green = new SKPaint { Color = new SKColor(0x1E, 0x7B, 0x34), IsAntialias = false })
            canvas.DrawRect(new SKRect(0, Upper, Canvas, Canvas), green);
        Band(canvas, title, 0, Upper, 26f, 13f, 3);
        Band(canvas, label, Upper, Canvas, 20f, 12f, 1);
        using var snapshot = surface.Snapshot();
        using var png = snapshot.Encode(SKEncodedImageFormat.Png, 100);
        return Convert.ToBase64String(png.ToArray());
    }

    static void Band(SKCanvas canvas, string text, float top, float bottom, float largest, float smallest, int lines) =>
        Band(canvas, text, top, bottom, largest, smallest, lines, SKColors.White);

    static void Band(SKCanvas canvas, string text, float top, float bottom, float largest, float smallest, int lines, SKColor color)
    {
        if (text.Length == 0) return;
        using var typeface = SKTypeface.FromFamilyName("Segoe UI", SKFontStyleWeight.SemiBold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
                             ?? SKTypeface.Default;
        using var paint = new SKPaint { IsAntialias = true, Color = color };
        var maxWidth = Canvas - 2 * SidePad;
        for (var size = largest; size >= smallest; size -= 1f)
        {
            using var font = new SKFont(typeface, size);
            var rows = Wrap(font, text, maxWidth, lines);
            if (rows is null) continue;
            Rows(canvas, font, paint, rows, top, bottom);
            return;
        }
        using var tiny = new SKFont(typeface, smallest);
        var cut = text;
        IReadOnlyList<string>? fitted;
        while ((fitted = Wrap(tiny, cut + "…", maxWidth, lines)) is null && cut.Length > 1) cut = cut[..^1].TrimEnd();
        Rows(canvas, tiny, paint, fitted ?? [cut + "…"], top, bottom);
    }

    static IReadOnlyList<string>? Wrap(SKFont font, string text, float maxWidth, int lines)
    {
        var rows = new List<string>();
        var row = "";
        foreach (var word in text.Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var wider = row.Length == 0 ? word : row + " " + word;
            if (font.MeasureText(wider) <= maxWidth) { row = wider; continue; }
            if (row.Length > 0) rows.Add(row);
            if (font.MeasureText(word) > maxWidth) return null;
            row = word;
        }
        if (row.Length > 0) rows.Add(row);
        return rows.Count == 0 || rows.Count > lines ? null : rows;
    }

    static void Rows(SKCanvas canvas, SKFont font, SKPaint paint, IReadOnlyList<string> rows, float top, float bottom)
    {
        var metrics = font.Metrics;
        var line = metrics.Descent - metrics.Ascent;
        var block = line * rows.Count;
        var y = top + (bottom - top - block) / 2 - metrics.Ascent;
        foreach (var row in rows)
        {
            var x = (Canvas - font.MeasureText(row)) / 2;
            canvas.DrawText(row, x, y, SKTextAlign.Left, font, paint);
            y += line;
        }
    }

    public static string? Get(string name, string label, int textColor)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var key = Key(name, label, textColor);
        lock (Lock)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
            var file = Path.Combine(Dir, name + ".png");
            string? data = null;
            if (File.Exists(file))
            {
                try { data = Compose(file, label, textColor); }
                catch (Exception) { data = Convert.ToBase64String(File.ReadAllBytes(file)); }
            }
            Cache[key] = data;
            return data;
        }
    }

    static string Compose(string file, string label, int textColor)
    {
        using var source = SKBitmap.Decode(file) ?? throw new InvalidOperationException($"{file} ist kein Bild");
        using var trimmed = TrimTransparent(source);
        using var surface = SKSurface.Create(new SKImageInfo(Canvas, Canvas, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        var scale = Math.Min((Canvas - 2.0 * SidePad) / trimmed.Width, (double)IconArea / trimmed.Height);
        var width = (float)(trimmed.Width * scale);
        var height = (float)(trimmed.Height * scale);
        var x = (Canvas - width) / 2;
        var y = TextArea + (IconArea - height) / 2;
        using var image = SKImage.FromBitmap(trimmed);
        using var sampling = new SKPaint { IsAntialias = true };
        canvas.DrawImage(image, new SKRect(x, y, x + width, y + height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear), sampling);

        if (label.Length > 0) DrawLabel(canvas, label, textColor);

        using var snapshot = surface.Snapshot();
        using var png = snapshot.Encode(SKEncodedImageFormat.Png, 100);
        return Convert.ToBase64String(png.ToArray());
    }

    static void DrawLabel(SKCanvas canvas, string label, int textColor) =>
        Band(canvas, label, 0, TextArea, 36f, 16f, 2,
            new SKColor((byte)((textColor >> 16) & 0xFF), (byte)((textColor >> 8) & 0xFF), (byte)(textColor & 0xFF)));

    static SKBitmap TrimTransparent(SKBitmap source)
    {
        int minX = source.Width, minY = source.Height, maxX = -1, maxY = -1;
        for (var y = 0; y < source.Height; y++)
            for (var x = 0; x < source.Width; x++)
                if (source.GetPixel(x, y).Alpha > 8)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
        if (maxX < minX || maxY < minY) return source.Copy();
        var cropped = new SKBitmap(maxX - minX + 1, maxY - minY + 1);
        source.ExtractSubset(cropped, new SKRectI(minX, minY, maxX + 1, maxY + 1));
        return cropped.Copy();
    }
}
