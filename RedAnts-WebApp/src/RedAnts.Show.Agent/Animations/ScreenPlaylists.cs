namespace RedAnts.Show.Agent.Animations;

// Welche Playlist die Halle öffnen muss, sagt die Animation, nicht die Bildgrösse. Sie meldet
// zwei Dinge: ob die Bande mitläuft und ob das Scoreboard eingeblendet bleibt. Daraus ergeben
// sich die vier Playlists der Stratos:
//
//   live-scoreboard         STR_RA_Grafik_Screen_Scoreboard
//   live-voll               STR_RA_Grafik_Screen
//   live-bande-scoreboard   STR_RA_Grafik_Screen_Bande_Scoreboard
//   live-bande-voll         STR_RA_Grafik_Screen_Bande
//
// Aus der Höhe zu schliessen, was gemeint ist, wäre geraten: zwei Angaben, die dasselbe meinen,
// laufen früher oder später auseinander. Fehlt die passende Vorlage in einer Halle, bleibt es
// bei «live», damit sie nicht stumm wird.
public static class ScreenPlaylists
{
    public const string Live = "live";

    public const int WallHeight = 576;

    public const int FullHeight = 768;

    public static string Name(bool band, bool scoreboard) =>
        Live + (band ? "-bande" : "") + (scoreboard ? "-scoreboard" : "-voll");

    // Alle Namen, unter denen die Halle das Bild des Agenten zeigen kann. Eine Halle, die nur
    // die vier neuen Playlists kennt, darf nicht daran scheitern, dass «live» fehlt.
    public static IReadOnlyList<string> All { get; } =
    [
        Name(false, true), Name(false, false), Name(true, true), Name(true, false), Live,
    ];

    public static bool Is(string? name) =>
        name is { Length: > 0 } && All.Contains(name, StringComparer.OrdinalIgnoreCase);

    // Das kombinierte Bild der Halle: so breit wie die Bande, so hoch wie Screen und Bande
    // zusammen. Die Halle kann keine zwei NDI-Quellen nebeneinander zeigen, also ist es eine.
    public static (int Width, int Height) Canvas(Cloud.HallDevices hall) =>
        (hall.BandWidth, hall.LedSignalHeight + hall.BandSignalHeight);
}
