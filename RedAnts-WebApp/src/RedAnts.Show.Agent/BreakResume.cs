namespace RedAnts.Show.Agent;

public sealed record BreakPause(int Song, int Starts, double At);

public static class BreakResume
{
    public const double ShortPlay = 8;
    public const int MostStarts = 2;
    public const double PreRoll = 1;
    public const double LeastLeft = 15;

    public static readonly TimeSpan Hold = TimeSpan.FromMinutes(10);

    public static BreakPause? Next(BreakPause? pause, int song, double played, double position, double left)
    {
        if (song < 0) return null;
        var starts = pause is { } held && held.Song == song ? held.Starts + 1 : 1;
        if (played >= ShortPlay) return null;
        if (starts >= MostStarts) return null;
        if (left is > 0 and < LeastLeft) return null;
        return new BreakPause(song, starts, Math.Max(0, position - PreRoll));
    }
}
