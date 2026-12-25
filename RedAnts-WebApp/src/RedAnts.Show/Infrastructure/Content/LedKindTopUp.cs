using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

// Eine LED-Vorlage aus den Vorgaben, die in der Einrichtung noch fehlt, kommt dazu. Was dort
// schon steht, bleibt: die Befehle sind von Hand auf die Anlage der Halle abgestimmt.
//
// Vier davon braucht der Agent zwingend, damit die Halle sein Bild überhaupt zeigt: je eine
// Playlist für mit und ohne Bande, mit und ohne Scoreboard.
public static class LedKindTopUp
{
    public const string SettingKey = "Show:Led:Kinds";
    public const string Version = "1-grafik";

    public static ShowSetup? Fill(ShowSetup show)
    {
        var missing = Missing(show);
        return missing.Count == 0 ? null : show with { Led = [.. show.Led, .. missing] };
    }

    public static IReadOnlyList<LedTemplate> Missing(ShowSetup show) =>
        ShowDefaults.LedTemplates
            .Where(standard => show.Led.All(stored => !stored.Event.Equals(standard.Event, StringComparison.OrdinalIgnoreCase)))
            .ToList();
}
