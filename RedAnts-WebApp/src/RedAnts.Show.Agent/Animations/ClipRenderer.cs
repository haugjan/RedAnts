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
        var width = Width;
        var height = Height;
        var duration = await OpenAsync(tools, url, stop);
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
                await CaptureAsync(tools, ClipTiming.At(shot, duration), pixels, width, height, Scale, stop);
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
        var width = Width;
        var height = Height;
        var duration = await OpenAsync(tools, AnnouncedPageOf(job), stop);
        var pixels = new byte[width * height * 4];
        await CaptureAsync(tools, duration, pixels, width, height, Scale, stop);
        Directory.CreateDirectory(ClipLibrary.Folder);
        await File.WriteAllBytesAsync(library.StillPathOf(job), Png(pixels, width, height), stop);
        return Stills.FromBgra(pixels, width, height);
    }

    string AnnouncedPageOf(ClipJob job)
    {
        if (!templates.Exists(job.Clip)) throw new InvalidOperationException($"Die Vorlage {AnimationTemplates.ClipFile(job.Clip)} fehlt");
        library.Announce(job);
        return $"{config.LocalBase}/animation/{AnimationTemplates.ClipFile(job.Clip)}?job={Uri.EscapeDataString(job.Key)}";
    }

    async Task<double> OpenAsync(DevToolsSession tools, string url, CancellationToken stop)
    {
        await tools.SendAsync("Emulation.setDeviceMetricsOverride",
            new { width = StageWidth, height = StageHeight, deviceScaleFactor = Scale, mobile = false }, stop);
        await tools.SendAsync("Page.navigate", new { url }, stop);
        return await ReadyAsync(tools, stop);
    }

    static async Task CaptureAsync(DevToolsSession tools, double at, byte[] pixels, int width, int height, double scale, CancellationToken stop)
    {
        // Zwei Uhren, eine Zeit. Was ueber die Web-Animations-API laeuft, steht in
        // document.getAnimations() und wird direkt gesetzt. Eine Lottie-Datei laeuft
        // ueber ihre eigene Uhr und steht dort nicht; sie meldet stattdessen
        // window.clipSeek. Eine Seite, die das nicht kennt, ignoriert den Aufruf.
        var ms = at.ToString(CultureInfo.InvariantCulture);
        await tools.EvaluateAsync($"document.getAnimations().forEach(a=>{{a.currentTime={ms}}});window.clipSeek&&window.clipSeek({ms});1", stop);
        var shot = await tools.SendAsync("Page.captureScreenshot",
            new { format = "jpeg", quality = ClipTiming.ScreenshotQuality, clip = new { x = 0, y = 0, width = StageWidth, height = height / scale, scale = 1 } }, stop);
        Decode(Convert.FromBase64String(shot.GetProperty("data").GetString()!), pixels, width, height);
    }

    static async Task<double> ReadyAsync(DevToolsSession tools, CancellationToken stop)
    {
        for (var attempt = 0; attempt < 150; attempt++)
        {
            await Task.Delay(100, stop);
            JsonElement state;
            try { state = await tools.EvaluateAsync("window.clip||null", stop); }
            catch (InvalidOperationException) { continue; }
            if (state.ValueKind != JsonValueKind.Object) continue;
            if (state.TryGetProperty("ready", out var ready) && ready.GetBoolean()) return state.GetProperty("duration").GetDouble();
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
