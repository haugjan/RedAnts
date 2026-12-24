namespace RedAnts.Show.Agent.Animations;

// Welche Playlist die Halle öffnen muss, hängt daran, ob das Scoreboard eingeblendet bleibt.
// Mit Scoreboard sieht der Screen 576 Zeilen, im Vollbild deckt er es zu und hat 768. Welche
// Fassung vorliegt, sagt der gerenderte Clip mit seiner Höhe, und die Namen der LED-Vorlagen
// spiegeln die Playlists der Stratos:
//
//   live-bande-scoreboard   STR_RA_Grafik_Screen_Bande_Scoreboard
//   live-bande-voll         STR_RA_Grafik_Screen_Bande
//
// Die Bande ist immer dabei, denn die Halle bekommt ein einziges Bild mit allem darin. Fehlt die
// passende Vorlage, bleibt es beim alten «live», damit eine Halle ohne die neuen Playlists nicht
// stumm wird.
public static class ScreenPlaylists
{
    public const string Live = "live";

    public const int WallHeight = 576;

    public const int FullHeight = 768;

    public static string Name(bool full) => Live + "-bande" + (full ? "-voll" : "-scoreboard");

    // Das kombinierte Bild der Halle: so breit wie die Bande, so hoch wie Screen und Bande
    // zusammen. Die Halle kann keine zwei NDI-Quellen nebeneinander zeigen, also ist es eine.
    public static (int Width, int Height) Canvas(Cloud.HallDevices hall) =>
        (hall.BandWidth, hall.LedSignalHeight + hall.BandSignalHeight);

    public static bool IsFull(int clipHeight, Cloud.HallDevices hall) =>
        clipHeight - hall.BandSignalHeight >= FullHeight;
}
