using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

// Ein neuer Einblender aus den Vorgaben kommt in eine Einrichtung, die ihn noch nicht kennt.
// Was dort schon steht, bleibt unangetastet: die Felder sind von Hand nachgeführt worden.
public static class TitleKindTopUp
{
    public const string SettingKey = "Show:Titles:Kinds";
    public const string Version = "1-emptynet";

    public static ShowSetup? Fill(ShowSetup show)
    {
        var missing = Missing(show);
        return missing.Count == 0 ? null : show with { Titles = [.. show.Titles, .. missing] };
    }

    public static IReadOnlyList<OverlayTitle> Missing(ShowSetup show) =>
        ShowDefaults.OverlayTitles
            .Where(standard => show.Titles.All(stored => !stored.Kind.Equals(standard.Kind, StringComparison.OrdinalIgnoreCase)))
            .ToList();
}
