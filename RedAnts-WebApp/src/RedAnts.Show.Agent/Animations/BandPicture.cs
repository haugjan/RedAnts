using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

// A picture for the LED band. The band is one long strip, so a file is first drawn onto that
// strip and only then packed into the segments the hall's system expects. A file that already
// has the band's shape is taken as it is; anything else is fitted to the full length and
// centred, because a sponsor logo stretched over sixteen times its width is worth nothing.
internal static unsafe class BandPicture
{
    public static NdiFrame Of(string file, int length, int height, int strips)
    {
        using var unrolled = Unrolled(file, length, height);
        using var packed = BandStrips.Pack(unrolled, strips);
        return Stills.FromBgra(packed.Bytes, packed.Width, packed.Height);
    }

    static SKBitmap Unrolled(string file, int length, int height)
    {
        using var source = SKBitmap.Decode(file) ?? throw new InvalidDataException($"{Path.GetFileName(file)} ist kein lesbares Bild");
        var bitmap = new SKBitmap(new SKImageInfo(length, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);
        using var image = SKImage.FromBitmap(source);
        canvas.DrawImage(image, Fit(source.Width, source.Height, length, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        canvas.Flush();
        return bitmap;
    }

    // Keeps the file's own proportions and centres what is left over.
    static SKRect Fit(int width, int height, int length, int tall)
    {
        if (width <= 0 || height <= 0) return new SKRect(0, 0, length, tall);
        var scale = Math.Min((float)length / width, (float)tall / height);
        var drawn = new SKSize(width * scale, height * scale);
        var left = (length - drawn.Width) / 2;
        var top = (tall - drawn.Height) / 2;
        return new SKRect(left, top, left + drawn.Width, top + drawn.Height);
    }
}
