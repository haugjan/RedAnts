namespace RedAnts.Show.Agent.Animations;

internal static unsafe class Nv12Pixels
{
    public static byte[] Black(int width, int height)
    {
        var frame = new byte[width * height * 3 / 2];
        frame.AsSpan(0, width * height).Fill(16);
        frame.AsSpan(width * height).Fill(128);
        return frame;
    }

    public static void PlaceOnTop(byte[] source, int sourceHeight, byte[] target, int targetHeight, int width)
    {
        source.AsSpan(0, width * sourceHeight).CopyTo(target);
        source.AsSpan(width * sourceHeight, width * sourceHeight / 2).CopyTo(target.AsSpan(width * targetHeight));
    }

    // Lays an unrolled band picture into the stacked segments the hall's system expects. NV12
    // keeps brightness and colour in two planes, and the colour plane has half the rows, so both
    // are moved separately. Segment one holds the left end of the band.
    public static byte[] PackStrips(byte[] source, int length, int height, int strips)
    {
        if (strips < 1) throw new ArgumentOutOfRangeException(nameof(strips));
        if (length % strips != 0) throw new ArgumentException("Die Bandenbreite teilt sich nicht in ganze Segmente", nameof(length));
        if (height % 2 != 0) throw new ArgumentException("Die Bandenhöhe muss gerade sein", nameof(height));
        var width = length / strips;
        var tall = height * strips;
        var target = new byte[width * tall * 3 / 2];
        for (var strip = 0; strip < strips; strip++)
            for (var row = 0; row < height; row++)
                source.AsSpan(row * length + strip * width, width)
                    .CopyTo(target.AsSpan((strip * height + row) * width));
        var fromColour = length * height;
        var toColour = width * tall;
        for (var strip = 0; strip < strips; strip++)
            for (var row = 0; row < height / 2; row++)
                source.AsSpan(fromColour + row * length + strip * width, width)
                    .CopyTo(target.AsSpan(toColour + (strip * height / 2 + row) * width));
        return target;
    }

    public static void FromBgra(byte* source, byte[] target, int width, int height)
    {
        var bgra = (IntPtr)source;
        fixed (byte* pinned = target)
        {
            var nv12 = (IntPtr)pinned;
            Parallel.For(0, height / 2, row => ConvertRowPair((byte*)bgra, (byte*)nv12, width, height, row));
        }
    }

    static void ConvertRowPair(byte* bgra, byte* nv12, int width, int height, int row)
    {
        var stride = width * 4;
        var top = bgra + (long)row * 2 * stride;
        var bottom = top + stride;
        var lumaTop = nv12 + (long)row * 2 * width;
        var lumaBottom = lumaTop + width;
        var chroma = nv12 + (long)width * height + (long)row * width;
        for (var x = 0; x < width; x += 2, top += 8, bottom += 8, lumaTop += 2, lumaBottom += 2, chroma += 2)
        {
            lumaTop[0] = Luma(top);
            lumaTop[1] = Luma(top + 4);
            lumaBottom[0] = Luma(bottom);
            lumaBottom[1] = Luma(bottom + 4);
            int b = top[0] + top[4] + bottom[0] + bottom[4];
            int g = top[1] + top[5] + bottom[1] + bottom[5];
            int r = top[2] + top[6] + bottom[2] + bottom[6];
            chroma[0] = (byte)Math.Clamp((-26 * r - 87 * g + 112 * b + 512) / 1024 + 128, 16, 240);
            chroma[1] = (byte)Math.Clamp((112 * r - 102 * g - 10 * b + 512) / 1024 + 128, 16, 240);
        }
    }

    static byte Luma(byte* pixel) =>
        (byte)Math.Clamp((47 * pixel[2] + 157 * pixel[1] + 16 * pixel[0] + 128) / 256 + 16, 16, 235);
}
