using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

// A picture for the band comes either unrolled, as the long strip the hall sees, or already cut
// into the stacked segments the hall's system expects. Both are allowed and told apart by the
// file's own measurements, so nobody has to say which one they uploaded.
internal static unsafe class BandPicture
{
    public static NdiFrame Of(string file, int width, int signalHeight, bool unrolled, int strips)
    {
        using var source = SKBitmap.Decode(file) ?? throw new InvalidDataException($"{Path.GetFileName(file)} ist kein lesbares Bild");
        if (!unrolled) return Frame(Fitted(source, width, signalHeight));
        using var cut = BandStrips.Pack(source, strips);
        return Frame(cut);
    }

    static NdiFrame Frame(SKBitmap bitmap)
    {
        using (bitmap) return Stills.FromBgra(bitmap.Bytes, bitmap.Width, bitmap.Height);
    }

    // Keeps the file's own proportions and centres what is left over, so a logo meant for one
    // segment is not pulled across the whole band.
    static SKBitmap Fitted(SKBitmap source, int width, int height)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);
        if (source.Width > 0 && source.Height > 0)
        {
            var scale = Math.Min((float)width / source.Width, (float)height / source.Height);
            var drawn = new SKSize(source.Width * scale, source.Height * scale);
            var left = (width - drawn.Width) / 2;
            var top = (height - drawn.Height) / 2;
            using var image = SKImage.FromBitmap(source);
            canvas.DrawImage(image, new SKRect(left, top, left + drawn.Width, top + drawn.Height),
                new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        }
        canvas.Flush();
        return bitmap;
    }
}
