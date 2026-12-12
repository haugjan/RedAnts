using System.Buffers.Binary;
using System.Text;
using RedAnts.Domain;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.LedMedia;
using RedAnts.Show.Features.LedMedia.Infrastructure;
using Xunit;

namespace RedAnts.Show.Tests.LedMedia;

public class LedMediaTests
{
    private static byte[] Png(int width, int height)
    {
        var bytes = new byte[33];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R' }.CopyTo(bytes, 0);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), height);
        return bytes;
    }

    private static byte[] Jpeg(int width, int height)
    {
        byte[] app0 = [0xFF, 0xE0, 0x00, 0x10, .. Encoding.ASCII.GetBytes("JFIF\0"), 1, 1, 0, 0, 1, 0, 1, 0, 0];
        var sof = new byte[] { 0xFF, 0xC0, 0x00, 0x11, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1 };
        return [0xFF, 0xD8, .. app0, .. sof, 0xFF, 0xD9];
    }

    private static byte[] Box(string type, params byte[][] parts)
    {
        var body = parts.SelectMany(p => p).ToArray();
        var box = new byte[8 + body.Length];
        BinaryPrimitives.WriteInt32BigEndian(box, box.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(box, 4);
        body.CopyTo(box, 8);
        return box;
    }

    private static byte[] Mp4(int width, int height)
    {
        var tkhd = new byte[84];
        BinaryPrimitives.WriteUInt32BigEndian(tkhd.AsSpan(76), (uint)width << 16);
        BinaryPrimitives.WriteUInt32BigEndian(tkhd.AsSpan(80), (uint)height << 16);
        var audio = new byte[84];
        var ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom"), new byte[4], Encoding.ASCII.GetBytes("isomavc1"));
        // The audio track comes first and has no picture size; the video track's size counts.
        return [.. ftyp, .. Box("moov", Box("trak", Box("tkhd", audio)), Box("trak", Box("tkhd", tkhd)))];
    }

    [Fact]
    public void The_size_of_a_png_comes_from_its_header() =>
        Assert.Equal((1920, 996), MediaSize.Of(new MemoryStream(Png(1920, 996))));

    [Fact]
    public void The_size_of_a_jpeg_comes_from_its_frame_marker() =>
        Assert.Equal((1920, 996), MediaSize.Of(new MemoryStream(Jpeg(1920, 996))));

    [Fact]
    public void The_size_of_a_clip_comes_from_its_video_track() =>
        Assert.Equal((1920, 996), MediaSize.Of(new MemoryStream(Mp4(1920, 996))));

    private static byte[] LargeBox(string type, byte[] body)
    {
        var box = new byte[16 + body.Length];
        BinaryPrimitives.WriteUInt32BigEndian(box, 1);
        Encoding.ASCII.GetBytes(type).CopyTo(box, 4);
        BinaryPrimitives.WriteUInt64BigEndian(box.AsSpan(8), (ulong)box.Length);
        body.CopyTo(box, 16);
        return box;
    }

    [Fact]
    public void The_size_of_a_clip_is_found_behind_the_media_data_without_reading_it()
    {
        var video = new byte[84];
        BinaryPrimitives.WriteUInt32BigEndian(video.AsSpan(76), 1920u << 16);
        BinaryPrimitives.WriteUInt32BigEndian(video.AsSpan(80), 996u << 16);
        var ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom"), new byte[4], Encoding.ASCII.GetBytes("isomavc1"));
        var mdat = LargeBox("mdat", new byte[3 * 1024 * 1024]);
        var moov = Box("moov", Box("mvhd", new byte[100]), Box("trak", Box("tkhd", video)));
        var file = new CountingStream([.. ftyp, .. Box("free", new byte[8]), .. mdat, .. moov]);

        Assert.Equal((1920, 996), MediaSize.Of(file));
        Assert.True(file.BytesRead < 1024, $"read {file.BytesRead} bytes");
    }

    [Fact]
    public void A_clip_without_a_video_track_has_no_size() =>
        Assert.Null(MediaSize.Of(new MemoryStream([.. Box("ftyp", new byte[8]), .. Box("moov", Box("trak", Box("tkhd", new byte[84])))])));

    private sealed class CountingStream(byte[] bytes) : MemoryStream(bytes)
    {
        public long BytesRead { get; private set; }

        public override int Read(Span<byte> buffer)
        {
            var read = base.Read(buffer);
            BytesRead += read;
            return read;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = base.Read(buffer, offset, count);
            BytesRead += read;
            return read;
        }
    }

    [Fact]
    public void Something_else_has_no_size() =>
        Assert.Null(MediaSize.Of(new MemoryStream(Encoding.UTF8.GetBytes("kein Bild, nur ein Text ohne Kopf"))));

    [Theory]
    [InlineData("cup.png", LedMediaKinds.Picture)]
    [InlineData("Cup.JPG", LedMediaKinds.Picture)]
    [InlineData("intro.mp4", LedMediaKinds.Clip)]
    [InlineData("Gastro.HTML", LedMediaKinds.Html)]
    [InlineData("intro.mov", null)]
    [InlineData("gastro.htm", null)]
    [InlineData("logo.svg", null)]
    public void The_file_name_decides_between_picture_clip_and_page(string file, string? kind) =>
        Assert.Equal(kind, LedMediaKinds.Of(file));

    [Fact]
    public void Every_kind_carries_its_own_limit()
    {
        Assert.Equal(UploadLedMedium.MaxPictureBytes, UploadLedMedium.MaxBytesOf(LedMediaKinds.Picture));
        Assert.Equal(UploadLedMedium.MaxClipBytes, UploadLedMedium.MaxBytesOf(LedMediaKinds.Clip));
        Assert.Equal(UploadLedMedium.MaxHtmlBytes, UploadLedMedium.MaxBytesOf(LedMediaKinds.Html));
    }

    [Fact]
    public void Ids_follow_the_name_and_stay_unique()
    {
        var library = new LedMediaLibrary([new LedMedium("cup-halbfinal", "Cup-Halbfinal", LedMediaKinds.Picture, "k1")]);

        Assert.Equal("cup-halbfinal-2", library.NewId("Cup Halbfinal"));
        Assert.Equal("intro", library.NewId("Intro"));
    }

    [Fact]
    public void A_medium_needs_a_name_and_a_known_kind()
    {
        Assert.Throws<ValidationException>(() => new LedMediaLibrary([new LedMedium("a", " ", LedMediaKinds.Picture, "k")]).Validated());
        Assert.Throws<ValidationException>(() => new LedMediaLibrary([new LedMedium("a", "A", "gif", "k")]).Validated());
        Assert.Throws<ValidationException>(() => new LedMediaLibrary(
            [new LedMedium("a", "A", LedMediaKinds.Picture, "k"), new LedMedium("A", "B", LedMediaKinds.Clip, "l")]).Validated());
    }

    [Fact]
    public void Showing_a_medium_needs_the_led_wall() =>
        Assert.Equal([BoardFunctions.LedId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Steps,
            Steps: [new KeyStep(KeyActions.LedMedium, KeyActions.MediumPrefix + "cup")])));

    [Fact]
    public void A_sequence_needs_the_led_wall_too() =>
        Assert.Equal([BoardFunctions.LedId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Steps,
            Steps: [new KeyStep(KeyActions.LedLoop, KeyActions.LoopTarget(["lidl", "kempa"]))])));

    [Fact]
    public void The_sequence_keeps_the_chosen_media_and_their_order()
    {
        var target = KeyActions.LoopTarget(["update-fitness", "kempa", "ochsner"]);

        Assert.Equal("schleife:update-fitness,kempa,ochsner", target);
        Assert.Equal(["update-fitness", "kempa", "ochsner"], KeyActions.LoopIds(target));
        Assert.Empty(KeyActions.LoopIds(KeyActions.MediumPrefix + "update-fitness"));
    }
}
