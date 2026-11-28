namespace RedAnts.Show.Agent.Animations;

internal sealed record NdiFrame(byte[] Data, int Width, int Height)
{
    public static NdiFrame Black(int width, int height) => new(Nv12Pixels.Black(width, height), width, height);

    public NdiFrame Copy() => new((byte[])Data.Clone(), Width, Height);
}
