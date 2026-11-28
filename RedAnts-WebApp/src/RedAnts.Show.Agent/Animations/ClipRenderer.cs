using System.Runtime.InteropServices;
using System.Text.Json;
using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipRenderer(AgentConfig config, ClipLibrary library)
{
    public const int Width = 1920;
    public const int Height = 996;
    public const int Fps = 50;
    const int StageWidth = 1024;
    const int StageHeight = 576;
    public const double MinimumLength = 9000;
    const double FinalStill = 1000;
    const double Scale = (double)Width / StageWidth;

    public async Task RenderAsync(HeadlessBrowser browser, ClipJob job, CancellationToken stop)
    {
        var tools = browser.Session;
        library.Announce(job);
        await tools.SendAsync("Emulation.setDeviceMetricsOverride",
            new { width = StageWidth, height = StageHeight, deviceScaleFactor = Scale, mobile = false }, stop);
        await tools.SendAsync("Page.navigate", new { url = $"{config.LocalBase}/animation/render.html?job={Uri.EscapeDataString(job.Key)}" }, stop);
        var duration = await ReadyAsync(tools, stop);
        var frames = (int)Math.Ceiling(Math.Max(duration + FinalStill, MinimumLength) / 1000 * Fps);
        var moving = (int)Math.Ceiling(duration / 1000 * Fps) + 1;

        Directory.CreateDirectory(ClipLibrary.Folder);
        var target = library.PathOf(job);
        var part = Path.Combine(ClipLibrary.Folder, job.Key + ".part.mp4");
        if (File.Exists(part)) File.Delete(part);
        var pixels = new byte[Width * Height * 4];
        using (var writer = new ClipWriter(part, Width, Height, Fps))
        {
            for (var frame = 0; frame < frames; frame++)
            {
                if (frame > moving)
                {
                    writer.Write(pixels);
                    continue;
                }
                var at = Math.Min(frame * 1000.0 / Fps, duration);
                await tools.EvaluateAsync($"document.getAnimations().forEach(a=>{{a.currentTime={at.ToString(System.Globalization.CultureInfo.InvariantCulture)}}});1", stop);
                var shot = await tools.SendAsync("Page.captureScreenshot",
                    new { format = "png", optimizeForSpeed = true, clip = new { x = 0, y = 0, width = StageWidth, height = Height / Scale, scale = 1 } }, stop);
                Decode(Convert.FromBase64String(shot.GetProperty("data").GetString()!), pixels);
                writer.Write(pixels);
            }
        }
        File.Move(part, target, overwrite: true);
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
        throw new TimeoutException("Die Animation wurde nicht bereit");
    }

    static void Decode(byte[] png, byte[] pixels)
    {
        using var source = SKBitmap.Decode(png) ?? throw new InvalidDataException("Bild nicht lesbar");
        var info = new SKImageInfo(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var target = new SKBitmap(info);
        if (source.Width == Width && source.Height == Height && source.ColorType == SKColorType.Bgra8888)
            source.CopyTo(target, SKColorType.Bgra8888);
        else
            source.ScalePixels(target, new SKSamplingOptions(SKFilterMode.Linear));
        Marshal.Copy(target.GetPixels(), pixels, 0, pixels.Length);
    }
}
