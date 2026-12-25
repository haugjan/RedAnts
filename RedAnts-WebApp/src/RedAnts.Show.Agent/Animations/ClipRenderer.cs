using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using RedAnts.Show.Agent.Cloud;
using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipRenderer(AgentConfig config, PayloadStore payload, ClipLibrary library, AnimationTemplates templates)
{
    public const int Fps = ClipTiming.Fps;
    const int StageWidth = 1024;
    const int StageHeight = 576;

    public int Width => payload.Hall.Devices.LedWidth;
    public int Height => payload.Hall.Devices.LedHeight;
    double Scale => (double)Width / StageWidth;

    public Task RenderAsync(HeadlessBrowser browser, ClipJob job, CancellationToken stop) =>
        RenderPageAsync(browser, AnnouncedPageOf(job), library.PathOf(job), stop);

    public async Task RenderPageAsync(HeadlessBrowser browser, string url, string target, CancellationToken stop)
    {
        var tools = browser.Session;
        var shape = await OpenAsync(tools, url, stop);
        var width = shape.Width;
        var height = shape.Height;
        var duration = shape.Duration;
        library.Note(target, shape.Band, shape.Scoreboard);
        var frames = ClipTiming.Frames(duration);
        var shots = ClipTiming.Shots(duration);

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var part = Path.ChangeExtension(target, ".part.mp4");
        if (File.Exists(part)) File.Delete(part);
        var pixels = new byte[width * height * 4];
        using (var writer = new ClipWriter(part, width, height, Fps))
        {
            var written = 0;
            for (var shot = 0; shot < shots && written < frames; shot++)
            {
                await CaptureAsync(tools, ClipTiming.At(shot, duration), pixels, width, height, stop);
                writer.Write(pixels);
                written++;
                for (var copy = 1; copy < ClipTiming.Repeat && written < frames; copy++, written++) writer.WriteAgain();
            }
            for (; written < frames; written++) writer.WriteAgain();
        }
        File.Move(part, target, overwrite: true);
    }

    internal async Task<NdiFrame> StillAsync(HeadlessBrowser browser, ClipJob job, CancellationToken stop)
    {
        var tools = browser.Session;
        var shape = await OpenAsync(tools, AnnouncedPageOf(job), stop);
        // Auch das Endbild sagt schon, was der Clip sagt. Ohne diese Notiz oeffnete die Halle fuer
        // ein nachgeholtes Bild die Playlist, die der Standard vermutet, und nicht die richtige.
        library.Note(library.PathOf(job), shape.Band, shape.Scoreboard);
        var width = shape.Width;
        var height = shape.Height;
        var pixels = new byte[width * height * 4];
        await CaptureAsync(tools, shape.Duration, pixels, width, height, stop);
        Directory.CreateDirectory(ClipLibrary.Folder);
        await File.WriteAllBytesAsync(library.StillPathOf(job), Png(pixels, width, height), stop);
        return Stills.FromBgra(pixels, width, height);
    }

    // Die Halle bekommt ein einziges Bild: oben der Screen, darunter die gestapelten
    // Bandenstreifen. Sie kann keine zwei NDI-Quellen nebeneinander zeigen, also wird hier
    // schon zusammengesetzt, was dort zusammengehoert. Wie gross das Bild ist, sagt die
    // Animation selbst, sobald sie bereit ist: sie kennt ihre Hoehe und die Masse der Halle.
    string AnnouncedPageOf(ClipJob job)
    {
        if (!templates.Exists(job.Clip)) throw new InvalidOperationException($"Die Vorlage {AnimationTemplates.ClipFile(job.Clip)} fehlt");
        library.Announce(job);
        var hall = payload.Hall.Devices;
        return $"{config.LocalBase}/animation/{AnimationTemplates.ClipFile(job.Clip)}?job={Uri.EscapeDataString(job.Key)}"
             + $"&flaeche=halle&bw={hall.BandWidth}&bh={hall.BandHeight}&bn={hall.BandStrips}";
    }

    async Task<ClipShape> OpenAsync(DevToolsSession tools, string url, CancellationToken stop)
    {
        await tools.SendAsync("Emulation.setDeviceMetricsOverride",
            new { width = StageWidth, height = StageHeight, deviceScaleFactor = Scale, mobile = false }, stop);
        await tools.SendAsync("Page.navigate", new { url }, stop);
        var shape = await ReadyAsync(tools, stop);
        if (shape.Width == Width && shape.Height == Height) return shape;
        await tools.SendAsync("Emulation.setDeviceMetricsOverride",
            new { width = shape.Width, height = shape.Height, deviceScaleFactor = 1, mobile = false }, stop);
        return shape;
    }

    static async Task CaptureAsync(DevToolsSession tools, double at, byte[] pixels, int width, int height, CancellationToken stop)
    {
        // Zwei Uhren, eine Zeit. Was ueber die Web-Animations-API laeuft, steht in
        // document.getAnimations() und wird direkt gesetzt. Eine Lottie-Datei laeuft
        // ueber ihre eigene Uhr und steht dort nicht; sie meldet stattdessen
        // window.clipSeek. Eine Seite, die das nicht kennt, ignoriert den Aufruf.
        var ms = at.ToString(CultureInfo.InvariantCulture);
        await tools.EvaluateAsync($"document.getAnimations().forEach(a=>{{a.currentTime={ms}}});window.clipSeek&&window.clipSeek({ms});1", stop);
        var shot = await tools.SendAsync("Page.captureScreenshot",
            new { format = "jpeg", quality = ClipTiming.ScreenshotQuality, clip = new { x = 0, y = 0, width, height, scale = 1 } }, stop);
        Decode(Convert.FromBase64String(shot.GetProperty("data").GetString()!), pixels, width, height);
    }

    async Task<ClipShape> ReadyAsync(DevToolsSession tools, CancellationToken stop)
    {
        for (var attempt = 0; attempt < 150; attempt++)
        {
            await Task.Delay(100, stop);
            JsonElement state;
            try { state = await tools.EvaluateAsync("window.clip||null", stop); }
            catch (InvalidOperationException) { continue; }
            if (state.ValueKind != JsonValueKind.Object) continue;
            if (state.TryGetProperty("ready", out var ready) && ready.GetBoolean())
                return new ClipShape(
                    state.GetProperty("duration").GetDouble(),
                    state.TryGetProperty("width", out var breit) && breit.TryGetInt32(out var w) && w > 0 ? w : Width,
                    state.TryGetProperty("height", out var hoch) && hoch.TryGetInt32(out var h) && h > 0 ? h : Height,
                    state.TryGetProperty("band", out var bande) && bande.ValueKind == JsonValueKind.True,
                    !state.TryGetProperty("scoreboard", out var board) || board.ValueKind != JsonValueKind.False);
            throw new InvalidOperationException(state.TryGetProperty("error", out var error) ? error.GetString() : "Animation lädt nicht");
        }
        throw new TimeoutException("Die Seite hat window.clip = { ready: true, duration: <Millisekunden> } nicht gesetzt");
    }

    static void Decode(byte[] encoded, byte[] pixels, int width, int height)
    {
        using var source = SKBitmap.Decode(encoded) ?? throw new InvalidDataException("Bild nicht lesbar");
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var target = new SKBitmap(info);
        if (source.Width == width && source.Height == height && source.ColorType == SKColorType.Bgra8888)
            source.CopyTo(target, SKColorType.Bgra8888);
        else
            source.ScalePixels(target, new SKSamplingOptions(SKFilterMode.Linear));
        Marshal.Copy(target.GetPixels(), pixels, 0, pixels.Length);
    }

    static byte[] Png(byte[] bgra, int width, int height)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        Marshal.Copy(bgra, 0, bitmap.GetPixels(), bgra.Length);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 90);
        return data.ToArray();
    }
}

// Was die Animation meldet, sobald sie bereit ist: wie lange sie dauert, wie gross ihr Bild
// ist und was darin steckt. Die beiden Flaggen entscheiden, welche Playlist die Halle oeffnet.
internal sealed record ClipShape(double Duration, int Width, int Height, bool Band, bool Scoreboard);
