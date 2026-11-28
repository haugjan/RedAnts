using System.Runtime.InteropServices;

namespace RedAnts.Show.Agent.Animations;

[StructLayout(LayoutKind.Sequential)]
internal struct NdiSendCreate
{
    public IntPtr Name;
    public IntPtr Groups;
    public byte ClockVideo;
    public byte ClockAudio;
}
