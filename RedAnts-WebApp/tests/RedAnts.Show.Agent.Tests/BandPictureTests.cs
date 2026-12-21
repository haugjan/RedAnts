using SkiaSharp;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// Band material may be delivered either way: unrolled as the long strip the hall sees, or
// already cut into stacked segments. The file's own measurements say which one it is.
public class BandPictureTests
{
    static string Picture(int width, int height)
    {
        var file = Path.Combine(Path.GetTempPath(), $"bande-{Guid.NewGuid():N}.png");
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(bitmap))
        {
            // Four coloured quarters, so a wrong cut is visible as a wrong order.
            var colours = new[] { SKColors.Red, SKColors.Lime, SKColors.Blue, SKColors.Yellow };
            for (var i = 0; i < colours.Length; i++)
            {
                using var fill = new SKPaint { Color = colours[i] };
                canvas.DrawRect(new SKRect(i * width / 4f, 0, (i + 1) * width / 4f, height), fill);
            }
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(file, data.ToArray());
        return file;
    }

    static void With(int width, int height, Action<string> check)
    {
        var file = Picture(width, height);
        try { check(file); }
        finally { File.Delete(file); }
    }

    [Theory]
    // Dreifachturnhalle: ausgerollt 9216 × 192, gesendet 2304 × 768.
    [InlineData(9216, 192, 4, 2304, 768)]
    // AXA Arena: ausgerollt 5760 × 90, gesendet 960 × 540.
    [InlineData(5760, 90, 6, 960, 540)]
    public void An_unrolled_picture_is_cut_into_the_halls_segments(int length, int tall, int strips, int width, int signal)
    {
        With(length, tall, file =>
        {
            var frame = BandPicture.Of(file, width, signal, unrolled: true, strips);

            Assert.Equal((width, signal), (frame.Width, frame.Height));
        });
    }

    [Fact]
    public void A_picture_already_cut_goes_out_as_it_is()
    {
        With(2304, 768, file =>
        {
            var frame = BandPicture.Of(file, 2304, 768, unrolled: false, 4);

            Assert.Equal((2304, 768), (frame.Width, frame.Height));
        });
    }

    [Fact]
    public void A_picture_of_another_shape_keeps_its_proportions_instead_of_being_stretched()
    {
        With(200, 200, file =>
        {
            var frame = BandPicture.Of(file, 2304, 768, unrolled: false, 4);

            Assert.Equal((2304, 768), (frame.Width, frame.Height));
        });
    }

    [Fact]
    public void A_file_that_is_not_a_picture_says_so()
    {
        var file = Path.Combine(Path.GetTempPath(), $"bande-{Guid.NewGuid():N}.png");
        File.WriteAllText(file, "kein Bild");
        try { Assert.Throws<InvalidDataException>(() => BandPicture.Of(file, 2304, 768, unrolled: false, 4)); }
        finally { File.Delete(file); }
    }

    [Theory]
    [InlineData(9216, 192, true)]
    [InlineData(2304, 768, false)]
    [InlineData(0, 0, false)]
    public void The_measurements_decide_whether_a_file_still_has_to_be_cut(int width, int height, bool unrolled)
    {
        var medium = new LedMediumPayload("x", "Bande", LedMediumPayload.Clip, "u", width, height);

        Assert.Equal(unrolled, medium.Measures(9216, 192));
    }
}
