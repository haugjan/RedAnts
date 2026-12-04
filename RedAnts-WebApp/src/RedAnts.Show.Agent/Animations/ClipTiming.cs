namespace RedAnts.Show.Agent.Animations;

public static class ClipTiming
{
    public const int Fps = 50;
    public const int CaptureFps = 25;
    public const int Repeat = Fps / CaptureFps;
    public const double FinalStill = 1000;
    public const int ScreenshotQuality = 92;
    public const string PipelineVersion = "2";

    public static int Shots(double duration) => (int)Math.Ceiling(duration / 1000 * CaptureFps) + 1;

    public static int Frames(double duration) => (int)Math.Ceiling((duration + FinalStill) / 1000 * Fps);

    public static double At(int shot, double duration) => Math.Min(shot * 1000.0 / CaptureFps, duration);
}
