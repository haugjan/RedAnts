using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RedAnts.Show.Agent.Animations;

[SupportedOSPlatform("windows")]
internal static unsafe partial class MediaFoundation
{
    public static readonly Guid SourceReaderEnableVideoProcessing = new("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
    public static readonly Guid SourceReaderEnableAdvancedVideoProcessing = new("0f81da2c-b537-4672-a8b2-a681b17307a3");
    public static readonly Guid ReadWriteEnableHardwareTransforms = new("a634a91c-822b-41b9-a494-4de4643612b0");
    public static readonly Guid SinkWriterDisableThrottling = new("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");
    public static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    public static readonly Guid Subtype = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    public static readonly Guid FrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");
    public static readonly Guid FrameRate = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    public static readonly Guid PixelAspectRatio = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    public static readonly Guid InterlaceMode = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    public static readonly Guid DefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    public static readonly Guid MinimumDisplayAperture = new("d7388766-18fe-48c6-a177-ee894867c8c4");
    public static readonly Guid AverageBitrate = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    public static readonly Guid Mpeg2Profile = new("ad76a80b-2d5c-4e0b-b375-64e520137036");
    public static readonly Guid YuvMatrix = new("3e23d450-2c75-4d25-a00e-b91670d12327");
    public static readonly Guid VideoPrimaries = new("dbfbe4d7-0740-4ee0-8192-850ab0e21935");
    public static readonly Guid TransferFunction = new("5fb0fce9-be5c-4935-a811-ec838f8eed93");
    public static readonly Guid NominalRange = new("c21b8ee5-b956-4071-8daf-325edf5cab11");
    public static readonly Guid RateControlMode = new("1c0608e9-370c-4710-8a58-cb6181c42423");
    public static readonly Guid Quality = new("fcbf57a3-7ea5-4b0c-9644-69b40c39c391");
    public static readonly Guid PresentationDuration = new("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
    public static readonly Guid Video = new("73646976-0000-0010-8000-00AA00389B71");
    public static readonly Guid Nv12 = new("3231564E-0000-0010-8000-00AA00389B71");
    public static readonly Guid H264 = new("34363248-0000-0010-8000-00AA00389B71");

    public const uint FirstVideoStream = 0xFFFFFFFC;
    public const uint AllStreams = 0xFFFFFFFE;
    public const uint MediaSource = 0xFFFFFFFF;
    public const uint EndOfStream = 0x2;
    public const uint ProfileHigh = 100;
    public const uint Progressive = 2;
    public const uint Bt709 = 1;
    public const uint PrimariesBt709 = 2;
    public const uint Transfer709 = 5;
    public const uint VideoRange = 2;

    static readonly Lazy<bool> Started = new(() =>
    {
        Check(MFStartup(0x20070, 0), "MFStartup");
        return true;
    });

    [LibraryImport("mfplat.dll")]
    private static partial int MFStartup(uint version, uint flags);

    [LibraryImport("mfplat.dll")]
    private static partial int MFCreateAttributes(out IntPtr attributes, uint size);

    [LibraryImport("mfplat.dll")]
    private static partial int MFCreateMediaType(out IntPtr type);

    [LibraryImport("mfplat.dll")]
    private static partial int MFCreateSample(out IntPtr sample);

    [LibraryImport("mfplat.dll")]
    private static partial int MFCreateMemoryBuffer(uint length, out IntPtr buffer);

    [LibraryImport("mfreadwrite.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MFCreateSourceReaderFromURL(string url, IntPtr attributes, out IntPtr reader);

    [LibraryImport("mfreadwrite.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MFCreateSinkWriterFromURL(string url, IntPtr byteStream, IntPtr attributes, out IntPtr writer);

    public static void Start() => _ = Started.Value;

    public static void Check(int hr, string what)
    {
        if (hr < 0) throw new InvalidOperationException($"Media Foundation: {what} fehlgeschlagen (0x{hr:X8})");
    }

    public static IntPtr Slot(IntPtr obj, int slot) => (*(IntPtr**)obj)[slot];

    public static void Release(IntPtr obj)
    {
        if (obj != IntPtr.Zero) ((delegate* unmanaged[Stdcall]<IntPtr, uint>)Slot(obj, 2))(obj);
    }

    public static IntPtr Attributes(params (Guid Key, uint Value)[] values)
    {
        Check(MFCreateAttributes(out var attributes, (uint)values.Length), "MFCreateAttributes");
        foreach (var (key, value) in values) SetUInt32(attributes, key, value);
        return attributes;
    }

    public static IntPtr MediaType()
    {
        Check(MFCreateMediaType(out var type), "MFCreateMediaType");
        return type;
    }

    public static IntPtr Sample()
    {
        Check(MFCreateSample(out var sample), "MFCreateSample");
        return sample;
    }

    public static IntPtr MemoryBuffer(int length)
    {
        Check(MFCreateMemoryBuffer((uint)length, out var buffer), "MFCreateMemoryBuffer");
        return buffer;
    }

    public static IntPtr SourceReader(string path, IntPtr attributes)
    {
        Check(MFCreateSourceReaderFromURL(Path.GetFullPath(path), attributes, out var reader), $"Öffnen von {Path.GetFileName(path)}");
        return reader;
    }

    public static IntPtr SinkWriter(string path, IntPtr attributes)
    {
        Check(MFCreateSinkWriterFromURL(Path.GetFullPath(path), IntPtr.Zero, attributes, out var writer), $"Anlegen von {Path.GetFileName(path)}");
        return writer;
    }

    public static int GetUInt32(IntPtr attributes, Guid key, out uint value)
    {
        uint result;
        var hr = ((delegate* unmanaged[Stdcall]<IntPtr, Guid*, uint*, int>)Slot(attributes, 7))(attributes, &key, &result);
        value = result;
        return hr;
    }

    public static int GetUInt64(IntPtr attributes, Guid key, out ulong value)
    {
        ulong result;
        var hr = ((delegate* unmanaged[Stdcall]<IntPtr, Guid*, ulong*, int>)Slot(attributes, 8))(attributes, &key, &result);
        value = result;
        return hr;
    }

    public static int GetBlob(IntPtr attributes, Guid key, Span<byte> target)
    {
        uint size;
        fixed (byte* buffer = target)
            return ((delegate* unmanaged[Stdcall]<IntPtr, Guid*, byte*, uint, uint*, int>)Slot(attributes, 15))(attributes, &key, buffer, (uint)target.Length, &size);
    }

    public static void SetUInt32(IntPtr attributes, Guid key, uint value) =>
        Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, uint, int>)Slot(attributes, 21))(attributes, &key, value), "SetUINT32");

    public static void SetUInt64(IntPtr attributes, Guid key, ulong value) =>
        Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, ulong, int>)Slot(attributes, 22))(attributes, &key, value), "SetUINT64");

    public static void SetPair(IntPtr attributes, Guid key, int high, int low) =>
        SetUInt64(attributes, key, ((ulong)(uint)high << 32) | (uint)low);

    public static void SetGuid(IntPtr attributes, Guid key, Guid value) =>
        Check(((delegate* unmanaged[Stdcall]<IntPtr, Guid*, Guid*, int>)Slot(attributes, 24))(attributes, &key, &value), "SetGUID");

    public static void SetBt709(IntPtr type)
    {
        SetUInt32(type, YuvMatrix, Bt709);
        SetUInt32(type, VideoPrimaries, PrimariesBt709);
        SetUInt32(type, TransferFunction, Transfer709);
        SetUInt32(type, NominalRange, VideoRange);
    }
}
