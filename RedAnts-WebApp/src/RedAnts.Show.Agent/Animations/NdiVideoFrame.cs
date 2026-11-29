using System.Runtime.InteropServices;

namespace RedAnts.Show.Agent.Animations;

[StructLayout(LayoutKind.Sequential)]
internal struct NdiVideoFrame
{
    public int Width;
    public int Height;
    public int FourCC;
    public int RateN;
    public int RateD;
    public float AspectRatio;
    public int FormatType;
    public long Timecode;
    public IntPtr Data;
    public int Stride;
    public IntPtr Metadata;
    public long Timestamp;
}
