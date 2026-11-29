namespace RedAnts.Show.Agent.Animations;

public static class ClipFile
{
    public static TimeSpan Duration(string path)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Clips lassen sich nur unter Windows lesen");
        using var reader = new ClipReader(path);
        return reader.Duration();
    }
}
