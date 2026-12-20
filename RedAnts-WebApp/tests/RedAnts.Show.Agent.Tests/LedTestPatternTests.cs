using SkiaSharp;
using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class LedTestPatternTests
{
    [Fact]
    public void The_wall_picture_has_the_signal_size()
    {
        using var picture = LedTestPattern.Bitmap(new LedTest(1920, 1080, 1920, 996));

        Assert.Equal((1920, 1080), (picture.Width, picture.Height));
    }

    [Fact]
    public void Outside_the_content_the_signal_stays_black()
    {
        using var picture = LedTestPattern.Bitmap(new LedTest(1024, 700, 1024, 576));

        Assert.Equal(SKColors.Black, picture.GetPixel(512, 650));
        Assert.NotEqual(SKColors.Black, picture.GetPixel(512, 300));
    }

    [Fact]
    public void The_content_sits_where_the_offset_says()
    {
        using var picture = LedTestPattern.Bitmap(new LedTest(1024, 700, 400, 200, Left: 100, Top: 50));

        Assert.Equal(SKColors.Black, picture.GetPixel(50, 25));
        Assert.NotEqual(SKColors.Black, picture.GetPixel(300, 150));
    }

    [Fact]
    public void A_band_travels_as_four_stacked_strips()
    {
        using var picture = LedTestPattern.Bitmap(new LedTest(ContentWidth: 1024, ContentHeight: 64, Band: true));

        Assert.Equal((256, 256), (picture.Width, picture.Height));
    }

    [Theory]
    // Dreifachturnhalle: vier Segmente zu 2304 × 192. AXA Arena: sechs zu 960 × 90.
    [InlineData(9216, 192, 4, 2304, 768)]
    [InlineData(5760, 90, 6, 960, 540)]
    public void A_hall_decides_how_many_strips_its_band_travels_in(int width, int height, int slices, int sentWidth, int sentHeight)
    {
        using var picture = LedTestPattern.Bitmap(new LedTest(ContentWidth: width, ContentHeight: height, Band: true, Slices: slices));

        Assert.Equal((sentWidth, sentHeight), (picture.Width, picture.Height));
    }

    [Fact]
    public void A_band_width_that_does_not_divide_is_trimmed_to_whole_strips()
    {
        var test = new LedTest(ContentWidth: 1026, ContentHeight: 64, Band: true).Sane();

        Assert.Equal(1024, test.ContentWidth);
        Assert.Equal((256, 256), (test.SentWidth, test.SentHeight));
    }

    [Fact]
    public void The_first_strip_carries_the_left_end_of_the_band()
    {
        var colours = new[] { SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow };
        using var band = new SKBitmap(new SKImageInfo(400, 10, SKColorType.Bgra8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(band))
            for (var i = 0; i < colours.Length; i++)
            {
                using var fill = new SKPaint { Color = colours[i] };
                canvas.DrawRect(new SKRect(i * 100, 0, (i + 1) * 100, 10), fill);
            }

        using var packed = BandStrips.Pack(band, 4);

        Assert.Equal((100, 40), (packed.Width, packed.Height));
        for (var i = 0; i < colours.Length; i++)
            Assert.Equal(colours[i], packed.GetPixel(50, i * 10 + 5));
    }
}
