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
    string Source = "",
    int Slices = 4)
{
    // The band travels as one picture that the hall's system cuts into this many strips and lays
    // side by side again. The Dreifachturnhalle uses four of 2304 × 192, the AXA Arena six of
    // 960 × 90, so the count belongs to the hall, not to the code.
    public const int MostSlices = 16;

    public const int Smallest = 16;
    public const int Largest = 16384;

    public static readonly LedTest Wall = new();

    public static readonly LedTest Strip = new(ContentWidth: 9216, ContentHeight: 192, Band: true);

    public int SentWidth => Band ? ContentWidth / Slices : SignalWidth;

    public int SentHeight => Band ? ContentHeight * Slices : SignalHeight;

    public string Describe => Band
        ? $"Bande {ContentWidth} × {ContentHeight} in {Slices} Streifen, gesendet als {SentWidth} × {SentHeight}"
        : $"Signal {SignalWidth} × {SignalHeight}, Inhalt {ContentWidth} × {ContentHeight} ab {Left}, {Top}";

    // Keeps a hand typed number from asking for a picture that cannot be drawn.
    public LedTest Sane()
    {
        var slices = Math.Clamp(Slices, 1, MostSlices);
        var content = new LedTest(
            Math.Clamp(SignalWidth, Smallest, Largest),
            Math.Clamp(SignalHeight, Smallest, Largest),
            Math.Clamp(ContentWidth, Smallest, Largest),
            Math.Clamp(ContentHeight, Smallest, Largest),
            Left, Top, Band, Machine.Trim(), Source.Trim(), slices);
        if (content.Band)
            return content with
            {
                ContentWidth = Math.Max(slices * Smallest, content.ContentWidth / slices * slices),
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
