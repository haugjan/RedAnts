using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// Rearranging a clip means reading it, moving rectangles and writing it again, which passes
// through both conversions. Colour is stored once per four pixels, so the way back is close
// rather than exact; these tests pin how close.
public unsafe class Nv12RoundTripTests
{
    static byte[] Bgra(int width, int height, Func<int, int, (byte B, byte G, byte R)> paint)
    {
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var (b, g, r) = paint(x, y);
                var at = (y * width + x) * 4;
                pixels[at] = b; pixels[at + 1] = g; pixels[at + 2] = r; pixels[at + 3] = 255;
            }
        return pixels;
    }

    static byte[] Around(byte[] bgra, int width, int height)
    {
        var nv12 = new byte[width * height * 3 / 2];
        fixed (byte* source = bgra) Nv12Pixels.FromBgra(source, nv12, width, height);
        var back = new byte[bgra.Length];
        fixed (byte* target = back) Nv12Pixels.ToBgra(nv12, target, width, height);
        return back;
    }

    [Theory]
    [InlineData(255, 0, 0)]
    [InlineData(0, 255, 0)]
    [InlineData(0, 0, 255)]
    [InlineData(255, 255, 255)]
    [InlineData(0, 0, 0)]
    [InlineData(122, 11, 15)]
    public void A_flat_colour_comes_back_as_itself(byte b, byte g, byte r)
    {
        const int width = 8, height = 4;
        var back = Around(Bgra(width, height, (_, _) => (b, g, r)), width, height);

        for (var at = 0; at < back.Length; at += 4)
        {
            Assert.InRange(back[at], Math.Max(0, b - 4), Math.Min(255, b + 4));
            Assert.InRange(back[at + 1], Math.Max(0, g - 4), Math.Min(255, g + 4));
            Assert.InRange(back[at + 2], Math.Max(0, r - 4), Math.Min(255, r + 4));
            Assert.Equal(255, back[at + 3]);
        }
    }

    [Fact]
    public void A_pattern_stays_where_it_was()
    {
        const int width = 16, height = 8;
        // Two halves, so a shifted or mirrored conversion would show up at once.
        var back = Around(Bgra(width, height, (x, _) => x < width / 2 ? ((byte)255, (byte)0, (byte)0) : ((byte)0, (byte)0, (byte)255)), width, height);

        var left = (2 * width + 2) * 4;
        var right = (2 * width + width - 2) * 4;
        Assert.InRange(back[left], 240, 255);
        Assert.InRange(back[right + 2], 240, 255);
    }
}
