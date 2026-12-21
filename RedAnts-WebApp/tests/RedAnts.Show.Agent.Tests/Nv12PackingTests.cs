using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// A moving picture for the band is packed frame by frame. NV12 keeps brightness and colour in
// two planes of different height, and getting that wrong shows up as colour sliding across the
// segments, which is hard to see in a hall and easy to see here.
public class Nv12PackingTests
{
    // Brightness carries the column number, colour carries the segment, so both are traceable.
    static byte[] Band(int length, int height)
    {
        var frame = new byte[length * height * 3 / 2];
        for (var row = 0; row < height; row++)
            for (var x = 0; x < length; x++)
                frame[row * length + x] = (byte)(x % 251);
        var colour = length * height;
        for (var row = 0; row < height / 2; row++)
            for (var x = 0; x < length; x++)
                frame[colour + row * length + x] = (byte)(200 - x % 199);
        return frame;
    }

    [Theory]
    [InlineData(9216, 192, 4)]
    [InlineData(5760, 90, 6)]
    [InlineData(400, 10, 4)]
    public void Every_segment_keeps_the_part_of_the_band_it_stands_for(int length, int height, int strips)
    {
        var width = length / strips;
        var packed = Nv12Pixels.PackStrips(Band(length, height), length, height, strips);

        Assert.Equal(width * height * strips * 3 / 2, packed.Length);
        for (var strip = 0; strip < strips; strip++)
            for (var x = 0; x < width; x += 97)
            {
                var fromBand = (byte)((strip * width + x) % 251);
                Assert.Equal(fromBand, packed[(strip * height + 3) * width + x]);
            }
    }

    [Fact]
    public void The_colour_plane_follows_its_own_segment_and_not_the_brightness()
    {
        const int length = 400, height = 10, strips = 4, width = length / strips;
        var packed = Nv12Pixels.PackStrips(Band(length, height), length, height, strips);
        var colour = width * height * strips;

        for (var strip = 0; strip < strips; strip++)
            for (var x = 0; x < width; x += 37)
            {
                var fromBand = (byte)(200 - (strip * width + x) % 199);
                Assert.Equal(fromBand, packed[colour + (strip * height / 2 + 2) * width + x]);
            }
    }

    [Fact]
    public void A_band_that_does_not_divide_into_whole_segments_is_refused()
    {
        Assert.Throws<ArgumentException>(() => Nv12Pixels.PackStrips(Band(400, 10), 401, 10, 4));
        Assert.Throws<ArgumentException>(() => Nv12Pixels.PackStrips(Band(400, 10), 400, 9, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => Nv12Pixels.PackStrips(Band(400, 10), 400, 10, 0));
    }
}
