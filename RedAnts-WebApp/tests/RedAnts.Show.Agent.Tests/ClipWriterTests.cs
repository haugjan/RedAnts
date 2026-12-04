using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipWriterTests
{
    [Fact]
    public void Fifty_frames_at_fifty_fps_make_a_one_second_clip()
    {
        if (!OperatingSystem.IsWindows()) return;
        var path = Path.Combine(Path.GetTempPath(), $"clipwriter-{Guid.NewGuid():N}.mp4");
        try
        {
            using (var writer = new ClipWriter(path, 1920, 1080, 50))
            {
                for (var i = 0; i < 50; i++) writer.Write(Solid(1920, 1080, i < 25 ? (byte)0 : (byte)255, i < 25 ? (byte)0 : (byte)255, 255));
            }

            Assert.True(new FileInfo(path).Length > 0);
            Assert.InRange(ClipFile.Duration(path).TotalSeconds, 0.95, 1.05);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_repeated_frame_lengthens_the_clip_without_a_new_picture()
    {
        if (!OperatingSystem.IsWindows()) return;
        var path = Path.Combine(Path.GetTempPath(), $"clipwriter-{Guid.NewGuid():N}.mp4");
        try
        {
            using (var writer = new ClipWriter(path, 1920, 1080, 50))
            {
                writer.Write(Solid(1920, 1080, 0, 0, 255));
                for (var i = 1; i < 100; i++) writer.WriteAgain();
            }

            Assert.InRange(ClipFile.Duration(path).TotalSeconds, 1.95, 2.05);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_repeat_before_the_first_picture_is_refused()
    {
        if (!OperatingSystem.IsWindows()) return;
        var path = Path.Combine(Path.GetTempPath(), $"clipwriter-{Guid.NewGuid():N}.mp4");
        try
        {
            using var writer = new ClipWriter(path, 64, 64, 50);
            Assert.Throws<InvalidOperationException>(writer.WriteAgain);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void A_frame_of_the_wrong_size_is_refused()
    {
        if (!OperatingSystem.IsWindows()) return;
        var path = Path.Combine(Path.GetTempPath(), $"clipwriter-{Guid.NewGuid():N}.mp4");
        try
        {
            using var writer = new ClipWriter(path, 64, 64, 50);
            Assert.Throws<ArgumentException>(() => writer.Write(new byte[64 * 4]));
        }
        finally
        {
            File.Delete(path);
        }
    }

    static byte[] Solid(int width, int height, byte blue, byte green, byte red)
    {
        var frame = new byte[width * height * 4];
        for (var i = 0; i < frame.Length; i += 4)
        {
            frame[i] = blue;
            frame[i + 1] = green;
            frame[i + 2] = red;
            frame[i + 3] = 255;
        }
        return frame;
    }
}
