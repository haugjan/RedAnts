using System.Buffers.Binary;

namespace RedAnts.Show.Features.LedMedia.Infrastructure;

public static class MediaSize
{
    public static (int Width, int Height)? Of(Stream picture)
    {
        picture.Position = 0;
        Span<byte> head = stackalloc byte[24];
        if (picture.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) < head.Length) return null;
        if (head[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (BinaryPrimitives.ReadInt32BigEndian(head[16..]), BinaryPrimitives.ReadInt32BigEndian(head[20..]));
        if (head[0] == 0xFF && head[1] == 0xD8) return JpegSize(picture);
        if (head[4..8].SequenceEqual("ftyp"u8)) return Mp4Size(picture);
        return null;
    }

    private static (int Width, int Height)? Mp4Size(Stream clip) => TrackSizeIn(clip, 0, clip.Length, 0);

    private static (int Width, int Height)? TrackSizeIn(Stream clip, long start, long end, int depth)
    {
        Span<byte> header = stackalloc byte[16];
        for (var at = start; at + 8 <= end;)
        {
            clip.Position = at;
            if (clip.ReadAtLeast(header[..8], 8, throwOnEndOfStream: false) < 8) return null;
            long size = BinaryPrimitives.ReadUInt32BigEndian(header);
            var headerSize = 8;
            if (size == 1)
            {
                if (clip.ReadAtLeast(header[8..], 8, throwOnEndOfStream: false) < 8) return null;
                size = (long)BinaryPrimitives.ReadUInt64BigEndian(header[8..]);
                headerSize = 16;
            }
            else if (size == 0) size = end - at;
            if (size < headerSize) return null;
            var boxEnd = Math.Min(end, at + size);
            var type = header[4..8];
            if (type.SequenceEqual("tkhd"u8) && TrackSize(clip, at + headerSize, boxEnd) is { } found) return found;
            if (depth < 2 && (type.SequenceEqual("moov"u8) || type.SequenceEqual("trak"u8))
                && TrackSizeIn(clip, at + headerSize, boxEnd, depth + 1) is { } inside) return inside;
            at = boxEnd;
        }
        return null;
    }

    private static (int Width, int Height)? TrackSize(Stream clip, long body, long end)
    {
        Span<byte> bytes = stackalloc byte[8];
        clip.Position = body;
        if (clip.ReadAtLeast(bytes[..1], 1, throwOnEndOfStream: false) < 1) return null;
        var sizes = body + (bytes[0] == 1 ? 88 : 76);
        if (sizes + 8 > end) return null;
        clip.Position = sizes;
        if (clip.ReadAtLeast(bytes, 8, throwOnEndOfStream: false) < 8) return null;
        var width = (int)(BinaryPrimitives.ReadUInt32BigEndian(bytes) >> 16);
        var height = (int)(BinaryPrimitives.ReadUInt32BigEndian(bytes[4..]) >> 16);
        return width > 0 && height > 0 ? (width, height) : null;
    }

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
