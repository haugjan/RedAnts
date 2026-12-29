using System.Runtime.InteropServices;
using SkiaSharp;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Screen und Bande liegen als zwei Dateien vor, die Halle bekommt ein Bild. Hier werden sie
// zusammengelegt, in genau der Form, die über die eine NDI-Quelle geht:
//
//     ┌──────────────┬───────────────┐
//     │   Screen     │   schwarz     │   oben, so hoch wie der Screen
//     ├──────────────┴───────────────┤
//     │   Bande, vier Streifen       │   darunter, 2304 × 768
//     └──────────────────────────────┘
//
// Die Bande kommt in jeder Form an, die das Material hergibt: schon gestapelt (2304 × 768),
// als langer Streifen über die ganze Runde oder über einen Teil davon (4608 × 192 läuft
// zweimal), oder als einzelnes Element (2304 × 192 läuft viermal). Welche es ist, sagt die
// Datei mit ihren eigenen Massen; niemand muss es dazuschreiben.
//
// Zwei Bilder ergeben ein Standbild, alles andere einen Clip. Wie lang der wird, richtet sich
// nach dem Material und nicht nach einer Zahl, die jemand eintippt: der Screen gibt die Länge
// vor, und wenn er ein Bild ist, die Bande.
public sealed class MediaPairs(PayloadStore payload, LedMediaFiles media, ILogger<MediaPairs> log)
{
    public static string Folder => Path.Combine(AgentConfig.DataDir, "paare");

    public const double PictureSeconds = 20;

    // Picture ist dieselbe Ansicht als Datei: die Vorschau im Bord zeigt, was wirklich auf der
    // Flaeche steht, und nicht nur den Screen-Teil davon.
    public sealed record Combined(string? Clip, NdiFrame? Still, string? Picture = null)
    {
        public bool IsClip => Clip is { Length: > 0 };

        public string? File => Clip ?? Picture;
    }

    public async Task<Combined> OfAsync(LedMediumPayload wall, LedMediumPayload? band, CancellationToken stop)
    {
        var shape = new HallShape(payload.Hall.Devices);
        var wallFile = wall.IsPicture ? await media.LocalAsync(wall, stop) : null;
        var wallClip = wall.IsClip ? await media.LocalAsync(wall, stop) : null;
        var bandFile = band is { IsPicture: true } ? await media.LocalAsync(band, stop) : null;
        var bandClip = band is { IsClip: true } ? await media.LocalAsync(band, stop) : null;

        Directory.CreateDirectory(Folder);
        var key = Path.Combine(Folder, Key(wall, band, shape));
        if (wallClip is null && bandClip is null)
            return await Task.Run(() => Frozen(key + ".png", wallFile, bandFile, shape), stop);

        var target = key + ".mp4";
        if (!File.Exists(target))
            await Task.Run(() => Write(target, wallFile, wallClip, bandFile, bandClip, shape, wall.Name, band?.Name), stop);
        return new Combined(target, null);
    }

    // Eine Animation, die nur den Screen beschreibt, mit einer Bande aus der Mediathek: beide
    // kommen in ein Bild, weil die Ausgabe immer die Masse der ganzen Halle hat und eine Bande
    // nebenher in dieser Halle niemand sieht.
    public async Task<string> OverAsync(string clip, LedMediumPayload band, CancellationToken stop)
    {
        var shape = new HallShape(payload.Hall.Devices);
        var bandFile = await media.LocalAsync(band, stop);
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, $"{Stamp(Path.GetFileNameWithoutExtension(clip))}+{Stamp(band.Id)}+{shape.Width}x{shape.Height}.mp4");
        if (!File.Exists(target))
            await Task.Run(() => Write(target, null, clip, band.IsPicture ? bandFile : null, band.IsClip ? bandFile : null,
                shape, Path.GetFileNameWithoutExtension(clip), band.Name), stop);
        return target;
    }

    // Derselbe Clip auf dem Hallenbild, unten schwarz: fuer eine Abfolge, in der andere
    // Stuecke eine Bande mitbringen. Die Halle oeffnet dann eine Playlist fuer die ganze
    // Flaeche, und ein Bild in Screengroesse stuende darin in der Ecke.
    public Task<string> OnHallAsync(string clip, CancellationToken stop)
    {
        var shape = new HallShape(payload.Hall.Devices);
        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, $"{Stamp(Path.GetFileNameWithoutExtension(clip))}+wand+{shape.Width}x{shape.Height}.mp4");
        if (File.Exists(target)) return Task.FromResult(target);
        return Task.Run(() =>
        {
            Write(target, null, clip, null, null, shape, Path.GetFileNameWithoutExtension(clip), null);
            return target;
        }, stop);
    }

    static Combined Frozen(string picture, string? wallFile, string? bandFile, HallShape shape)
    {
        var bgra = Ground(wallFile, bandFile, shape);
        if (!File.Exists(picture)) Save(picture, bgra, shape);
        return new Combined(null, Stills.FromBgra(bgra, shape.Width, shape.Height), picture);
    }

    static void Save(string picture, byte[] bgra, HallShape shape)
    {
        try
        {
            using var canvas = NewCanvas(shape.Width, shape.Height);
            Marshal.Copy(bgra, 0, canvas.GetPixels(), bgra.Length);
            using var image = SKImage.FromBitmap(canvas);
            using var data = image.Encode(SKEncodedImageFormat.Png, 85);
            using var stream = File.Create(picture);
            data.SaveTo(stream);
        }
        catch (IOException) { }
    }

    // Dieselbe Arbeit mit blossen Pfaden, damit sie sich mit echtem Material pruefen laesst.
    public static NdiFrame Still(string? wallFile, string? bandFile, HallShape shape) =>
        Stills.FromBgra(Ground(wallFile, bandFile, shape), shape.Width, shape.Height);

    public void Compose(string target, string? wallFile, string? wallClip, string? bandFile, string? bandClip, HallShape shape) =>
        Write(target, wallFile, wallClip, bandFile, bandClip, shape, Path.GetFileName(target), null);

    // Der Schluessel haengt an beiden Medien und an der Form der Halle: aendert sich eines,
    // entsteht ein neuer Clip. Die alten bleiben liegen, bis jemand den Ordner leert.
    static string Key(LedMediumPayload wall, LedMediumPayload? band, HallShape shape) =>
        $"{Stamp(wall.Id)}+{Stamp(band?.Id ?? "ohne")}+{shape.Width}x{shape.Height}";

    static string Stamp(string value) =>
        new([.. value.Where(c => char.IsLetterOrDigit(c) || c == '-').Take(40)]);

    // Gehört diese Datei zu dem Medium? Der Name beginnt mit seiner Kennung, und so lässt sich
    // aufräumen, ohne zu wissen, mit welcher Bande sie einmal zusammengelegt wurde.
    public static bool Belongs(string fileName, string mediumId) =>
        fileName.StartsWith(Stamp(mediumId) + "+", StringComparison.OrdinalIgnoreCase);

    // Ein Hallenbild aus einer Animation und einer Bande traegt vorn den Namen des Clips und
    // nicht die Kennung eines Mediums. Es gehoert trotzdem zu einem Medium, naemlich zu seiner
    // Bande, und darf beim Aufraeumen nicht mitgenommen werden.
    public static bool Carries(string fileName, string mediumId) =>
        fileName.Contains("+" + Stamp(mediumId) + "+", StringComparison.OrdinalIgnoreCase);

    // Der unbewegte Teil: was als Bild vorliegt, steht hier schon an seinem Platz, und was als
    // Clip kommt, bleibt schwarz und wird Bild fuer Bild darueber gelegt.
    static byte[] Ground(string? wallFile, string? bandFile, HallShape shape)
    {
        using var canvas = NewCanvas(shape.Width, shape.Height);
        using var paint = new SKCanvas(canvas);
        paint.Clear(SKColors.Black);
        if (wallFile is not null) DrawFile(paint, wallFile, new SKRect(0, 0, shape.WallWidth, shape.WallHeight));
        if (bandFile is not null) DrawBand(paint, bandFile, shape);
        paint.Flush();
        return canvas.Bytes;
    }

    static SKBitmap NewCanvas(int width, int height) =>
        new(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));

    static void DrawFile(SKCanvas canvas, string file, SKRect into)
    {
        using var source = SKBitmap.Decode(file);
        if (source is not null) DrawBitmap(canvas, source, into);
    }

    static void DrawBitmap(SKCanvas canvas, SKBitmap source, SKRect into)
    {
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, into, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }

    static void DrawBand(SKCanvas canvas, string file, HallShape shape)
    {
        using var source = SKBitmap.Decode(file);
        if (source is not null) DrawBandBitmap(canvas, source, shape);
    }

    // Ein Streifen wird so oft nebeneinander gelegt, wie er in die Runde passt, und danach in
    // die Zahl der Elemente gestapelt. Ein schon gestapeltes Bild kommt, wie es ist.
    static void DrawBandBitmap(SKCanvas canvas, SKBitmap source, HallShape shape)
    {
        var top = shape.WallHeight;
        if (source.Height > shape.BandHeight * 1.5f)
        {
            DrawBitmap(canvas, source, new SKRect(0, top, shape.Width, shape.Height));
            return;
        }
        using var image = SKImage.FromBitmap(source);
        var lang = Math.Max(1f, source.Width * (float)shape.BandHeight / Math.Max(1, source.Height));
        for (var strip = 0; strip < shape.BandStrips; strip++)
        {
            var row = new SKRect(0, top + strip * shape.BandHeight, shape.Width, top + (strip + 1) * shape.BandHeight);
            canvas.Save();
            canvas.ClipRect(row);
            var beginn = strip * shape.Width;
            for (var x = -(beginn % lang); x < shape.Width; x += lang)
                canvas.DrawImage(image, new SKRect(x, row.Top, x + lang, row.Bottom),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            canvas.Restore();
        }
    }

    void Write(string target, string? wallFile, string? wallClip, string? bandFile, string? bandClip,
        HallShape shape, string wallName, string? bandName)
    {
        var part = Path.ChangeExtension(target, ".part.mp4");
        if (File.Exists(part)) File.Delete(part);

        using var screen = wallClip is null ? null : new Source(wallClip, shape.WallWidth, shape.WallHeight);
        using var strip = bandClip is null ? null : new Source(bandClip, 0, 0);
        var ground = Ground(wallFile, bandFile, shape);
        var frames = Math.Max(1, (int)Math.Round(Seconds(screen, strip) * ClipTiming.Fps));

        using (var writer = new ClipWriter(part, shape.Width, shape.Height, ClipTiming.Fps))
        {
            var canvas = NewCanvas(shape.Width, shape.Height);
            using var paint = new SKCanvas(canvas);
            for (var i = 0; i < frames; i++)
            {
                Marshal.Copy(ground, 0, canvas.GetPixels(), ground.Length);
                if (screen?.At(i) is { } bild) DrawBitmap(paint, bild, new SKRect(0, 0, shape.WallWidth, shape.WallHeight));
                if (strip?.At(i) is { } streifen) DrawBandBitmap(paint, streifen, shape);
                paint.Flush();
                writer.Write(canvas.GetPixelSpan());
            }
            canvas.Dispose();
        }
        File.Move(part, target, overwrite: true);
        log.LogInformation("Paar {Wall} + {Band}: {Frames} Bilder {Width}x{Height}",
            wallName, bandName ?? "ohne Bande", frames, shape.Width, shape.Height);
    }

    static double Seconds(Source? screen, Source? strip) =>
        screen?.Seconds ?? strip?.Seconds ?? PictureSeconds;

    // Ein Clip als Bildquelle: liest der Reihe nach und haelt das letzte Bild, wenn er zu Ende
    // ist. So bestimmt der Screen die Laenge und die Bande laeuft nur mit, so weit sie reicht.
    sealed class Source : IDisposable
    {
        readonly ClipReader reader;
        readonly byte[] nv12;
        readonly SKBitmap bitmap;
        readonly double step;
        double shown = -1;
        bool over;

        public Source(string file, int fitWidth, int fitHeight)
        {
            reader = new ClipReader(file, fitWidth, fitHeight);
            nv12 = new byte[reader.FrameBytes];
            bitmap = NewCanvas(reader.Width, reader.Height);
            step = reader.RateD <= 0 ? 1 : (double)reader.RateN / reader.RateD / ClipTiming.Fps;
            Seconds = reader.Duration().TotalSeconds;
        }

        public double Seconds { get; }

        public SKBitmap? At(int frame)
        {
            var wanted = Math.Floor(frame * step);
            while (!over && shown < wanted)
            {
                if (!reader.Read(nv12)) { over = true; break; }
                shown++;
                unsafe { Nv12Pixels.ToBgra(nv12, (byte*)bitmap.GetPixels(), reader.Width, reader.Height); }
            }
            return shown < 0 ? null : bitmap;
        }

        public void Dispose()
        {
            bitmap.Dispose();
            reader.Dispose();
        }
    }
}

// Die Masse, in denen die Halle ihr Bild erwartet, an einer Stelle gerechnet.
public readonly record struct HallShape
{
    public HallShape(HallDevices hall)
    {
        WallWidth = hall.LedWidth;
        WallHeight = hall.LedSignalHeight;
        Width = hall.BandWidth;
        BandHeight = hall.BandHeight;
        BandStrips = hall.BandStrips;
        Height = WallHeight + hall.BandSignalHeight;
    }

    public int WallWidth { get; }
    public int WallHeight { get; }
    public int Width { get; }
    public int Height { get; }
    public int BandHeight { get; }
    public int BandStrips { get; }
}
