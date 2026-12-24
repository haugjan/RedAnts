using System.Text.RegularExpressions;

namespace RedAnts.Show.Agent.Animations;

// Welche Playlist die Halle für eine Animation öffnen muss, hängt an zwei Dingen: ob die Bande
// mitläuft und ob das Scoreboard eingeblendet bleibt. Mit Scoreboard sieht der Screen 576 Zeilen,
// im Vollbild deckt er es zu und hat die ganze Höhe. Die Vorlage sagt in ihrem Kopf, welche sie
// will, und der Name der LED-Vorlage spiegelt die vier Playlists der Stratos:
//
//   live-scoreboard         STR_RA_Grafik_Screen_Scoreboard
//   live-voll               STR_RA_Grafik_Screen
//   live-bande-scoreboard   STR_RA_Grafik_Screen_Bande_Scoreboard
//   live-bande-voll         STR_RA_Grafik_Screen_Bande
//
// Fehlt die passende Vorlage in der Halle, bleibt es beim alten «live». Eine Halle, die die vier
// nicht hat, verhält sich damit wie bisher, statt gar nichts mehr zu zeigen.
public static partial class ScreenPlaylists
{
    public const string Live = "live";

    public const int WallHeight = 576;

    public const int FullHeight = 768;

    public static string Name(bool band, bool full) =>
        Live + (band ? "-bande" : "") + (full ? "-voll" : "-scoreboard");

    public static int HeightOf(string html) =>
        Height().Match(html) is { Success: true } found && int.TryParse(found.Groups[1].Value, out var hoch) && hoch > 0
            ? hoch
            : WallHeight;

    [GeneratedRegex("""<meta\s+name="height"\s+content="(\d+)""", RegexOptions.IgnoreCase)]
    private static partial Regex Height();
}
