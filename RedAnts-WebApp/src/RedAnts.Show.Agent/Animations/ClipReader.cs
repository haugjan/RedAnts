using System.Runtime.Versioning;
using static RedAnts.Show.Agent.Animations.MediaFoundation;

namespace RedAnts.Show.Agent.Animations;

[SupportedOSPlatform("windows")]
internal sealed unsafe class ClipReader : IDisposable
{
    IntPtr reader;
    int stride;

    public ClipReader(string path, int fitWidth = 0, int fitHeight = 0)
    {
        Start();
        var attributes = Attributes((SourceReaderEnableAdvancedVideoProcessing, 1));
        try
        {
            reader = SourceReader(path, attributes);
        }
        finally
        {
            Release(attributes);
        }
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, int, int>)Slot(reader, 4))(reader, AllStreams, 0);
        ((delegate* unmanaged[Stdcall]<IntPtr, uint, int, int>)Slot(reader, 4))(reader, FirstVideoStream, 1);

        Decode(0, 0);
        // A film that does not carry the wall's own width is handed to the decoder again, this time
        // with the wall's signal size: Media Foundation scales it on the way out.
        if (fitWidth > 0 && fitHeight > 0 && Width != fitWidth) Decode(fitWidth, fitHeight);
    }

    void Decode(int width, int height)
    {
        var wanted = MediaType();
        try
        {
            SetGuid(wanted, MajorType, Video);
            SetGuid(wanted, Subtype, Nv12);
            if (width > 0 && height > 0) SetPair(wanted, FrameSize, width, height);
            Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, uint*, IntPtr, int>)Slot(reader, 7))(reader, FirstVideoStream, null, wanted), "NV12-Ausgabe");
        }
        finally
        {
            Release(wanted);
        }

        IntPtr current;
        Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)Slot(reader, 6))(reader, FirstVideoStream, &current), "Medientyp");
        try
        {
            GetUInt64(current, FrameSize, out var size);
            Width = (int)(size >> 32);
            Height = (int)(size & 0xFFFFFFFF);
            Span<byte> aperture = stackalloc byte[16];
            if (GetBlob(current, MinimumDisplayAperture, aperture) >= 0)
            {
                var visibleWidth = BitConverter.ToInt32(aperture[8..]);
                var visibleHeight = BitConverter.ToInt32(aperture[12..]);
                if (visibleWidth > 0 && visibleHeight > 0)
                {
                    Width = Math.Min(Width, visibleWidth);
                    Height = Math.Min(Height, visibleHeight);
                }
            }
            if (GetUInt64(current, FrameRate, out var rate) >= 0 && (rate & 0xFFFFFFFF) != 0)
            {
                RateN = (int)(rate >> 32);
                RateD = (int)(rate & 0xFFFFFFFF);
            }
            stride = GetUInt32(current, DefaultStride, out var s) >= 0 && (int)s > 0 ? (int)s : Width;
        }
        finally
        {
            Release(current);
        }
    }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int RateN { get; private set; } = 50;

    public int RateD { get; private set; } = 1;

    public int FrameBytes => Width * Height * 3 / 2;

    public bool Read(Span<byte> target)
    {
        while (true)
        {
            uint index, flags;
            long time;
            IntPtr sample;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, uint, uint*, uint*, long*, IntPtr*, int>)Slot(reader, 9))
                (reader, FirstVideoStream, 0, &index, &flags, &time, &sample), "ReadSample");
            if ((flags & EndOfStream) != 0)
            {
                Release(sample);
                return false;
            }
            if (sample == IntPtr.Zero) continue;
            try
            {
                CopyOut(sample, target);
                return true;
            }
            finally
            {
                Release(sample);
            }
        }
    }

    void CopyOut(IntPtr sample, Span<byte> target)
    {
        IntPtr buffer;
        Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(sample, 41))(sample, &buffer), "Buffer");
        try
        {
            byte* data;
            uint max, length;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, uint*, uint*, int>)Slot(buffer, 3))(buffer, &data, &max, &length), "Lock");
            try
            {
                var planeRows = (int)(length * 2 / 3 / (uint)stride);
                var source = new ReadOnlySpan<byte>(data, (int)length);
                var uvSource = planeRows * stride;
                var uvTarget = Width * Height;
                for (var y = 0; y < Height; y++)
                    source.Slice(y * stride, Width).CopyTo(target.Slice(y * Width, Width));
                for (var y = 0; y < Height / 2; y++)
                    source.Slice(uvSource + y * stride, Width).CopyTo(target.Slice(uvTarget + y * Width, Width));
            }
            finally
            {
                ((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(buffer, 4))(buffer);
            }
        }
        finally
        {
            Release(buffer);
        }
    }

    public TimeSpan Duration()
    {
        var variant = stackalloc byte[24];
        var key = PresentationDuration;
        Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, Guid*, byte*, int>)Slot(reader, 12))(reader, MediaSource, &key, variant), "Dauer");
        return TimeSpan.FromTicks(*(long*)(variant + 8));
    }

    public void Dispose()
    {
        Release(reader);
        reader = IntPtr.Zero;
    }
}
