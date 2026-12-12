using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipReaderFitTests
{
    [Fact]
    public void A_film_in_the_walls_width_is_read_as_it_is()
    {
        if (!OperatingSystem.IsWindows()) return;
        WithClip(1920, 996, path =>
        {
            using var reader = new ClipReader(path, 1920, 1080);

            Assert.Equal(1920, reader.Width);
            Assert.Equal(996, reader.Height);
        });
    }

    [Fact]
    public void A_smaller_film_is_scaled_to_the_signal()
    {
        if (!OperatingSystem.IsWindows()) return;
        WithClip(1024, 576, path =>
        {
            using var reader = new ClipReader(path, 1920, 1080);

            Assert.Equal(1920, reader.Width);
            Assert.Equal(1080, reader.Height);
            var frame = new byte[reader.FrameBytes];
            Assert.True(reader.Read(frame));
            Assert.Contains(frame[..(1920 * 1080)], luma => luma > 16);
        });
    }

    [Fact]
    public void Without_a_wanted_size_the_film_keeps_its_own()
    {
        if (!OperatingSystem.IsWindows()) return;
        WithClip(1024, 576, path =>
        {
            using var reader = new ClipReader(path);

            Assert.Equal(1024, reader.Width);
            Assert.Equal(576, reader.Height);
        });
    }

    static void WithClip(int width, int height, Action<string> check)
    {
        var path = Path.Combine(Path.GetTempPath(), $"clipreader-{Guid.NewGuid():N}.mp4");
        try
        {
            using (var writer = new ClipWriter(path, width, height, 50))
            {
                writer.Write(Solid(width, height));
                for (var i = 1; i < 25; i++) writer.WriteAgain();
            }
            check(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    static byte[] Solid(int width, int height)
    {
        var frame = new byte[width * height * 4];
        for (var i = 0; i < frame.Length; i += 4)
        {
            frame[i] = 40;
            frame[i + 1] = 200;
            frame[i + 2] = 240;
            frame[i + 3] = 255;
        }
        return frame;
    }
}
