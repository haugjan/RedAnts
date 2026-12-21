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

    // The way back, needed where a clip is read, rearranged and written again. Colour is stored
    // once per four pixels, so the round trip is not exact; for a band of logos that is fine.
    public static void ToBgra(byte[] source, byte* target, int width, int height)
    {
        fixed (byte* pinned = source)
        {
            var nv12 = (IntPtr)pinned;
            var bgra = (IntPtr)target;
            Parallel.For(0, height / 2, row => RestoreRowPair((byte*)nv12, (byte*)bgra, width, height, row));
        }
    }

    static void RestoreRowPair(byte* nv12, byte* bgra, int width, int height, int row)
    {
        var stride = width * 4;
        var top = bgra + (long)row * 2 * stride;
        var bottom = top + stride;
        var lumaTop = nv12 + (long)row * 2 * width;
        var lumaBottom = lumaTop + width;
        var chroma = nv12 + (long)width * height + (long)row * width;
        for (var x = 0; x < width; x += 2, top += 8, bottom += 8, lumaTop += 2, lumaBottom += 2, chroma += 2)
        {
            int u = chroma[0] - 128, v = chroma[1] - 128;
            Pixel(top, lumaTop[0], u, v);
            Pixel(top + 4, lumaTop[1], u, v);
            Pixel(bottom, lumaBottom[0], u, v);
            Pixel(bottom + 4, lumaBottom[1], u, v);
        }
    }

    // BT.709 with a limited range, the same the way out uses and the same the writer tags.
    static void Pixel(byte* bgra, byte luma, int u, int v)
    {
        var y = 298 * (luma - 16);
        bgra[0] = Pin((y + 541 * u + 128) >> 8);
        bgra[1] = Pin((y - 55 * u - 136 * v + 128) >> 8);
        bgra[2] = Pin((y + 459 * v + 128) >> 8);
        bgra[3] = 255;
    }

    static byte Pin(int value) => (byte)Math.Clamp(value, 0, 255);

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
