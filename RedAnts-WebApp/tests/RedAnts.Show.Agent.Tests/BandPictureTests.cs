using SkiaSharp;
using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// The band is long and flat. A picture is first drawn onto the unrolled strip and only then
// packed into the segments the hall's system expects, so what the wall gets is nearly square.
public class BandPictureTests
{
    static string Picture(int width, int height, SKColor colour)
    {
        var file = Path.Combine(Path.GetTempPath(), $"bande-{Guid.NewGuid():N}.png");
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
            canvas.Clear(colour);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(file, data.ToArray());
        return file;
    }

    [Theory]
    // Dreifachturnhalle: 9216 × 192 in vier Segmente. AXA Arena: 5760 × 90 in sechs.
    [InlineData(9216, 192, 4, 2304, 768)]
    [InlineData(5760, 90, 6, 960, 540)]
    public void A_picture_arrives_in_the_shape_the_hall_expects(int length, int height, int strips, int width, int tall)
    {
        var file = Picture(length, height, SKColors.Red);
        try
        {
            var frame = BandPicture.Of(file, length, height, strips);

            Assert.Equal((width, tall), (frame.Width, frame.Height));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_picture_of_another_shape_keeps_its_proportions_instead_of_being_stretched()
    {
        // A square logo on a strip sixteen times as wide must not be pulled apart; it is
        // fitted by height and centred, and the rest of the strip stays black.
        var file = Picture(200, 200, SKColors.Lime);
        try
        {
            var frame = BandPicture.Of(file, 3200, 200, 4);

            Assert.Equal((800, 800), (frame.Width, frame.Height));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void A_file_that_is_not_a_picture_says_so()
    {
        var file = Path.Combine(Path.GetTempPath(), $"bande-{Guid.NewGuid():N}.png");
        File.WriteAllText(file, "kein Bild");
        try
        {
            Assert.Throws<InvalidDataException>(() => BandPicture.Of(file, 3200, 200, 4));
        }
        finally { File.Delete(file); }
    }
}
