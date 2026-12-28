namespace RedAnts.Show.Infrastructure.Content;

// Die LED-Medien, die die Spieltags-Belegung beim Namen nennt. Sie liegen in der Mediathek im
// Backoffice; hier steht nur, wie sie heissen müssen, damit eine Taste sie findet.
public static class DeckPlanMedia
{
    public const string Fp = "FP Screen";
    public const string Ochsner = "Ochsner";
    public const string Kempa = "Kempa";
    public const string Update = "Update";
    public const string Elpag = "ELPAG";
    public const string Mobiliar = "Mobiliar";
    public const string Lidl = "LIDL";
    public const string LidlStart = "LIDL Anfang";

    // Werbung auf zwei Flächen: das Standbild steht auf dem Screen, der Clip läuft auf der
    // Bande. Eine Tafel, die ruhig dasteht, liest sich neben dem laufenden Band besser als
    // zwei Filme nebeneinander. Fehlt ein Standbild in der Mediathek, bleibt dort der Clip.
    public const string MobiliarStill = "Mobiliar Standbild";
    public const string LidlStill = "LIDL Standbild";

    // Der letzte Platz der Pausenschlaufe: auf dem Screen stehen ELPAG, Cembra und Brainsize
    // untereinander, auf der Bande laufen sie nacheinander, je sechs Sekunden. Solange der
    // Block fehlt, steht dort der alte ELPAG-Clip.
    public const string Partners = "Partner Block";

    // Die Werbung, die zur Auszeichnung der besten Spielerin läuft. Fehlt sie in der Mediathek,
    // bleibt der Schritt weg und die Taste spielt nur ihr Stück.
    public const string BestPlayerAd = "Wintidry";

    // Was da sein muss, damit die Belegung geschrieben wird. Der ELPAG-Clip steht nicht mehr
    // darin: die Schlaufe zeigt ihn nur noch, solange der Partner-Block fehlt.
    public static readonly IReadOnlyList<string> All =
        [Fp, Ochsner, Kempa, Update, Mobiliar, Lidl, LidlStart];

    public static readonly IReadOnlyList<string> BeforeGame = [Fp, Ochsner, Kempa, Update];
}
