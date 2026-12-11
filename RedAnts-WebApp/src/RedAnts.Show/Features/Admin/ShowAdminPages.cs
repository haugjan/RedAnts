namespace RedAnts.Show.Features.Admin;

public sealed record AdminPage(string Key, string Label, bool PerHall = false);

public static class ShowAdminPages
{
    public static IReadOnlyList<AdminPage> All { get; } =
    [
        new("hallen", "Hallen", PerHall: true),
        new("musik", "Musik"),
        new("buttons", "Buttons"),
        new("bord", "Bord"),
        new("bedienung", "Bedienung", PerHall: true),
        new("vmix", "vMix-Titel"),
        new("led", "LED-Vorlagen"),
        new("led-medien", "LED-Medien"),
        new("animationen", "Animationen"),
        new("spielerinnen", "Spielerinnen"),
    ];

    public static AdminPage Home => All[0];

    public static AdminPage Resolve(string? key) =>
        All.FirstOrDefault(page => page.Key.Equals(key ?? "", StringComparison.OrdinalIgnoreCase)) ?? Home;
}
