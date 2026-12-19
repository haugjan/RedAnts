using SkiaSharp;

namespace RedAnts.Show.Agent.Animations;

// The LED band is long and flat, too long to travel as one picture. Its width is cut into equal
// pieces that are stacked on top of each other, which gives a nearly square picture; the sedna
// cuts that apart again and lays the pieces side by side. Packing is therefore the last step
// before a band picture goes out, and the first strip holds the left end of the band.
internal static class BandStrips
{
    public static (int Width, int Height) PackedSize(int width, int height, int slices) =>
        (width / slices, height * slices);

    public static SKBitmap Pack(SKBitmap band, int slices)
    {
        if (slices < 1) throw new ArgumentOutOfRangeException(nameof(slices));
        var (width, height) = PackedSize(band.Width, band.Height, slices);
        var packed = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(packed);
        canvas.Clear(SKColors.Black);
        for (var i = 0; i < slices; i++)
        {
            var from = new SKRect(i * width, 0, (i + 1) * width, band.Height);
            var to = new SKRect(0, i * band.Height, width, (i + 1) * band.Height);
            canvas.DrawBitmap(band, from, to);
        }
        canvas.Flush();
        return packed;
    }
}
