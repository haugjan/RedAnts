using Microsoft.Extensions.Logging;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.TabBoards;
using RedAnts.Show.Features.TabBoards.Infrastructure;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Show.Infrastructure.Content;

// Das Bord ist Konfiguration, und Konfiguration gehört dem Verein. Hier entsteht es, wenn es
// noch keines gibt, und hier kommen die einmaligen Umbauten dazu, die eine neue Fassung
// braucht. Was der Bediener danach an einer Taste ändert, bleibt: eine Belegung, die bei
// jedem Start wieder dasselbe hineinschreibt, nähme ihm die Arbeit aus der Hand.
public sealed class TabBoardSeeder(
    ITabBoardRepository boards,
    IMusicLibrary music,
    ShowDocuments documents,
    ILogger<TabBoardSeeder> log) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken stop)
    {
        try
        {
            var current = await boards.GetAsync();
            if (current.IsEmpty) await SeedAsync();
            else await UpgradeAsync(current);
        }
        catch (Exception e)
        {
            log.LogError(e, "Das Tab-Bord konnte nicht angelegt oder nachgeführt werden; Admin und Hallen arbeiten mit dem gespeicherten Stand weiter");
        }
    }

    private async Task SeedAsync()
    {
        var library = (await music.AllAsync()).Select(m => (m.Id, m.Display)).ToList();
        var (board, _) = TabBoardUpgrades.Apply(TabBoardStart.Build(DefaultDecks.All, library), null);
        await boards.SaveAsync(board);
        log.LogInformation("Tab-Bord angelegt: {Leagues} Ligen, {Buttons} Buttons, {Decks} Decks",
            board.Leagues.Count, board.Buttons.Count, board.Decks.Count);
    }

    private async Task UpgradeAsync(TabBoard loaded)
    {
        var current = loaded.Revision > 0
            ? loaded
            : loaded with { Revision = TabBoardUpgrades.RevisionFromMarkers(await FormerMarkersAsync()) };
        var (board, applied) = TabBoardUpgrades.Apply(current, await documents.ReadAsync(TabBoardRepository.Key));
        if (applied.Count == 0 && board.Revision == loaded.Revision) return;
        await boards.SaveAsync(board);
        foreach (var upgrade in applied)
            log.LogInformation("Tab-Bord nachgeführt: {Upgrade}", upgrade.Message);
    }

    private async Task<IReadOnlySet<string>> FormerMarkersAsync()
    {
        var present = new HashSet<string>();
        foreach (var upgrade in TabBoardUpgrades.All)
            if (await documents.ReadAsync(upgrade.FormerKey) is not null) present.Add(upgrade.FormerKey);
        return present;
    }
}
