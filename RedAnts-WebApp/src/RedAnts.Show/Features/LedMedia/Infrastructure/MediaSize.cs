using System.Buffers.Binary;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

// Reads width and height from the header of a PNG, JPG or MP4 without decoding the file.
public static class MediaSize
{
    public static (int Width, int Height)? Of(Stream picture)
    {
        picture.Position = 0;
        Span<byte> head = stackalloc byte[24];
        if (picture.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) < head.Length) return null;
        // PNG: signature, then the IHDR chunk with width and height as big-endian integers.
        if (head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (BinaryPrimitives.ReadInt32BigEndian(head[16..]), BinaryPrimitives.ReadInt32BigEndian(head[20..]));
        if (head[0] == 0xFF && head[1] == 0xD8) return JpegSize(picture);
        if (head[4..8].SequenceEqual("ftyp"u8)) return Mp4Size(picture);
        return null;
    }

    // The video track's header box (tkhd) holds width and height as 16.16 fixed-point numbers.
    private static (int Width, int Height)? Mp4Size(Stream clip)
    {
        // Uploads arrive buffered; only another kind of stream is copied into memory first.
        ArraySegment<byte> bytes;
        if (clip is MemoryStream buffered && buffered.TryGetBuffer(out var segment)) bytes = segment;
        else
        {
            clip.Position = 0;
            var copy = new MemoryStream();
            clip.CopyTo(copy);
            bytes = new ArraySegment<byte>(copy.GetBuffer(), 0, (int)copy.Length);
        }
        var data = bytes.AsSpan();
        var tkhd = "tkhd"u8;
        for (var at = data.IndexOf(tkhd); at >= 0;)
        {
            var body = at + 4;
            // After version and flags: times, track id and duration (v1 has 64-bit times),
            // then reserved, layer, group, volume and the 3×3 matrix before width and height.
            var sizes = body + (data[body] == 1 ? 88 : 76);
            if (sizes + 8 <= data.Length)
            {
                var width = (int)(BinaryPrimitives.ReadUInt32BigEndian(data[sizes..]) >> 16);
                var height = (int)(BinaryPrimitives.ReadUInt32BigEndian(data[(sizes + 4)..]) >> 16);
                if (width > 0 && height > 0) return (width, height);
            }
            var next = data[(at + 4)..].IndexOf(tkhd);
            at = next < 0 ? -1 : at + 4 + next;
        }
        return null;
    }

    // Walks the JPEG segments to the first start-of-frame marker, which carries the size.
    private static (int Width, int Height)? JpegSize(Stream picture)
    {
        picture.Position = 2;
        Span<byte> segment = stackalloc byte[9];
        while (picture.ReadAtLeast(segment[..4], 4, throwOnEndOfStream: false) == 4)
        {
            if (segment[0] != 0xFF) return null;
            var marker = segment[1];
            var length = BinaryPrimitives.ReadUInt16BigEndian(segment[2..]);
            var frame = marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
            if (frame)
            {
                if (picture.ReadAtLeast(segment[4..9], 5, throwOnEndOfStream: false) < 5) return null;
                return (BinaryPrimitives.ReadUInt16BigEndian(segment[7..]), BinaryPrimitives.ReadUInt16BigEndian(segment[5..]));
            }
            picture.Seek(length - 2, SeekOrigin.Current);
        }
        return null;
    }
}
