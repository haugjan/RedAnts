using System.Text.Json.Serialization;
namespace RedAnts.Show.Domain;

public sealed record ShowSetup(
    IReadOnlyList<OverlayTitle> Titles,
    IReadOnlyList<LedTemplate> Led,
    [property: JsonIgnore] int Version = 0)
{
    public static ShowSetup Default => new(Hall.DefaultOverlayTitles, Hall.DefaultLedTemplates);

    public static readonly ShowSetup Empty = new([], []);

    public bool IsEmpty => Titles.Count == 0 && Led.Count == 0;
}
