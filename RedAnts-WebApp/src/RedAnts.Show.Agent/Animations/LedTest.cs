namespace RedAnts.Show.Agent.Animations;

// What the test picture should look like while the hall measures its wall or its band.
// Signal is what goes over NDI, Inhalt is the lit rectangle inside it; on the band the
// signal follows from the content, because the strips decide its size.
public sealed record LedTest(
    int SignalWidth = 1024,
    int SignalHeight = 576,
    int ContentWidth = 1024,
    int ContentHeight = 576,
    int Left = 0,
    int Top = 0,
    bool Band = false,
    string Machine = "",
    string Source = "")
{
    // The band arrives as one near square picture that the sedna cuts into this many strips
    // and lays side by side again.
    public const int Slices = 4;

    public const int Smallest = 16;
    public const int Largest = 8192;

    public static readonly LedTest Wall = new();

    public static readonly LedTest Strip = new(ContentWidth: 1024, ContentHeight: 64, Band: true);

    public int SentWidth => Band ? ContentWidth / Slices : SignalWidth;

    public int SentHeight => Band ? ContentHeight * Slices : SignalHeight;

    public string Describe => Band
        ? $"Bande {ContentWidth} × {ContentHeight}, gesendet als {SentWidth} × {SentHeight}"
        : $"Signal {SignalWidth} × {SignalHeight}, Inhalt {ContentWidth} × {ContentHeight} ab {Left}, {Top}";

    // Keeps a hand typed number from asking for a picture that cannot be drawn.
    public LedTest Sane()
    {
        var content = new LedTest(
            Math.Clamp(SignalWidth, Smallest, Largest),
            Math.Clamp(SignalHeight, Smallest, Largest),
            Math.Clamp(ContentWidth, Smallest, Largest),
            Math.Clamp(ContentHeight, Smallest, Largest),
            Left, Top, Band, Machine.Trim(), Source.Trim());
        if (content.Band)
            return content with
            {
                ContentWidth = Math.Max(Slices * Smallest, content.ContentWidth / Slices * Slices),
                Left = 0,
                Top = 0,
            };
        return content with
        {
            Left = Math.Clamp(content.Left, -content.ContentWidth, content.SignalWidth),
            Top = Math.Clamp(content.Top, -content.ContentHeight, content.SignalHeight),
        };
    }
}
