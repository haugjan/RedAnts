using System.Runtime.Versioning;
using static RedAnts.Show.Agent.Animations.MediaFoundation;

namespace RedAnts.Show.Agent.Animations;

public sealed unsafe class ClipWriter : IDisposable
{
    const int Bitrate = 25_000_000;
    const uint QualityBased = 3;
    const uint QualityLevel = 90;

    readonly int width;
    readonly int height;
    readonly int fps;
    readonly byte[] nv12;
    IntPtr writer;
    uint stream;
    long frames;

    public ClipWriter(string path, int width, int height, int fps)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Clips lassen sich nur unter Windows schreiben");
        if (width <= 0 || height <= 0 || width % 2 != 0 || height % 2 != 0) throw new ArgumentException("Breite und Höhe müssen gerade und positiv sein");
        if (fps <= 0) throw new ArgumentOutOfRangeException(nameof(fps));
        this.width = width;
        this.height = height;
        this.fps = fps;
        nv12 = new byte[width * height * 3 / 2];
        Open(path);
    }

    [SupportedOSPlatform("windows")]
    void Open(string path)
    {
        Start();
        var attributes = Attributes((ReadWriteEnableHardwareTransforms, 1), (SinkWriterDisableThrottling, 1));
        try
        {
            writer = SinkWriter(path, attributes);
        }
        finally
        {
            Release(attributes);
        }
        try
        {
            AddStream();
            Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(writer, 5))(writer), "BeginWriting");
        }
        catch
        {
            Release(writer);
            writer = IntPtr.Zero;
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    void AddStream()
    {
        var output = MediaType();
        try
        {
            SetGuid(output, MajorType, Video);
            SetGuid(output, Subtype, H264);
            SetUInt32(output, AverageBitrate, Bitrate);
            SetUInt32(output, Mpeg2Profile, ProfileHigh);
            Describe(output);
            uint index;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint*, int>)Slot(writer, 3))(writer, output, &index), "AddStream");
            stream = index;
        }
        finally
        {
            Release(output);
        }

        var input = MediaType();
        try
        {
            SetGuid(input, MajorType, Video);
            SetGuid(input, Subtype, Nv12);
            SetUInt32(input, DefaultStride, (uint)width);
            Describe(input);
            var encoding = Attributes((RateControlMode, QualityBased), (Quality, QualityLevel));
            try
            {
                var setInput = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, IntPtr, int>)Slot(writer, 4);
                if (setInput(writer, stream, input, encoding) < 0)
                    Check(setInput(writer, stream, input, IntPtr.Zero), "SetInputMediaType");
            }
            finally
            {
                Release(encoding);
            }
        }
        finally
        {
            Release(input);
        }
    }

    [SupportedOSPlatform("windows")]
    void Describe(IntPtr type)
    {
        SetUInt32(type, InterlaceMode, Progressive);
        SetPair(type, FrameSize, width, height);
        SetPair(type, FrameRate, fps, 1);
        SetPair(type, PixelAspectRatio, 1, 1);
        SetBt709(type);
    }

    public void Write(ReadOnlySpan<byte> bgra)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        ObjectDisposedException.ThrowIf(writer == IntPtr.Zero, this);
        if (bgra.Length < width * height * 4) throw new ArgumentException($"Ein Bild braucht {width * height * 4} Bytes, erhalten {bgra.Length}");
        fixed (byte* source = bgra)
            Nv12Pixels.FromBgra(source, nv12, width, height);
        Encode();
    }

    public void WriteAgain()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        ObjectDisposedException.ThrowIf(writer == IntPtr.Zero, this);
        if (frames == 0) throw new InvalidOperationException("Zuerst muss ein Bild geschrieben werden");
        Encode();
    }

    [SupportedOSPlatform("windows")]
    void Encode()
    {
        var buffer = MemoryBuffer(nv12.Length);
        var sample = IntPtr.Zero;
        try
        {
            byte* data;
            uint max, length;
            Check(((delegate* unmanaged[Stdcall]<IntPtr, byte**, uint*, uint*, int>)Slot(buffer, 3))(buffer, &data, &max, &length), "Lock");
            nv12.CopyTo(new Span<byte>(data, nv12.Length));
            ((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(buffer, 4))(buffer);
            Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, int>)Slot(buffer, 6))(buffer, (uint)nv12.Length), "SetCurrentLength");

            sample = Sample();
            Check(((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)Slot(sample, 42))(sample, buffer), "AddBuffer");
            Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)Slot(sample, 36))(sample, frames * 10_000_000 / fps), "SetSampleTime");
            Check(((delegate* unmanaged[Stdcall]<IntPtr, long, int>)Slot(sample, 38))(sample, (frames + 1) * 10_000_000 / fps - frames * 10_000_000 / fps), "SetSampleDuration");
            Check(((delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr, int>)Slot(writer, 6))(writer, stream, sample), "WriteSample");
            frames++;
        }
        finally
        {
            Release(sample);
            Release(buffer);
        }
    }

    public void Dispose()
    {
        if (writer == IntPtr.Zero || !OperatingSystem.IsWindows()) return;
        var finishing = writer;
        writer = IntPtr.Zero;
        try
        {
            if (frames > 0) Check(((delegate* unmanaged[Stdcall]<IntPtr, int>)Slot(finishing, 11))(finishing), "Finalize");
        }
        finally
        {
            Release(finishing);
        }
    }
}
