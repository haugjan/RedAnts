using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

// Turns a picture file into one NDI frame of the wall's size. Pictures are meant to have exactly
// that size; any other is scaled to fit on black so nothing is cut off or stretched.
internal static unsafe class Stills
{
    public static NdiFrame FromBgra(byte[] bgra, int width, int height)
    {
        var nv12 = new byte[width * height * 3 / 2];
        fixed (byte* source = bgra) Nv12Pixels.FromBgra(source, nv12, width, height);
        return new NdiFrame(nv12, width, height);
    }

    public static NdiFrame Of(string file, int width, int height)
    {
        using var source = SKBitmap.Decode(file) ?? throw new InvalidDataException($"{Path.GetFileName(file)} ist kein lesbares Bild");
        var info = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Black);
        var scale = Math.Min((float)width / source.Width, (float)height / source.Height);
        var w = source.Width * scale;
        var h = source.Height * scale;
        var x = (width - w) / 2;
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, new SKRect(x, 0, x + w, h), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        canvas.Flush();

        var pixels = new byte[width * height * 4];
        fixed (byte* target = pixels)
        {
            if (!surface.ReadPixels(info, (IntPtr)target, width * 4, 0, 0))
                throw new InvalidOperationException("Bild liess sich nicht umrechnen");
            var nv12 = new byte[width * height * 3 / 2];
            Nv12Pixels.FromBgra(target, nv12, width, height);
            return new NdiFrame(nv12, width, height);
        }
    }
}
