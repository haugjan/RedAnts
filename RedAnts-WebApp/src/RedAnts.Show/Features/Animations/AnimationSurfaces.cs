namespace RedAnts.Show.Features.Animations;

// Eine Vorlage beschreibt beide Flächen der Halle. Welche die Vorschau zeigt, wählt der
// Aufrufer; «halle» ist das Bild, das die Halle wirklich bekommt, und zeigt beide zugleich
// und auf demselben Takt.
public static class AnimationSurfaces
{
    public const string Wall = "wand";

    public const string Band = "bande";

    public const string Hall = "halle";

    public const int BandWidth = 2304;

    public const int BandHeight = 768;

    public static readonly IReadOnlyList<(string Id, string Label)> All =
    [
        (Wall, "Wand"),
        (Band, "Bande"),
        (Hall, "Halle"),
    ];

    public static (int Width, int Height) Size(string surface, int wallHeight) => surface switch
    {
        Band => (BandWidth, BandHeight),
        Hall => (BandWidth, wallHeight + BandHeight),
        _ => (1024, wallHeight),
    };
}
