using Microsoft.Extensions.Logging;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.LedMedia;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.TabBoards;
using RedAnts.Show.Features.TabBoards.Infrastructure;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Show.Infrastructure.Content;

public sealed class TabBoardSeeder(
    ITabBoardRepository boards,
    IMusicLibrary music,
    ILedMediaRepository ledMedia,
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
            await TopUpDeckPlanAsync();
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

    private async Task TopUpDeckPlanAsync()
    {
        if (await documents.ReadAsync(DeckPlanTopUp.SettingKey) == DeckPlanTopUp.Version) return;
        var board = await boards.GetAsync();
        var library = await ledMedia.GetAsync();
        if (DeckPlanTopUp.Fill(board, library, await music.AllAsync()) is not { } filled)
        {
            log.LogInformation("Tab-Bord: die Spieltags-Belegung wartet noch auf die LED-Medien {Missing}",
                string.Join(", ", DeckPlanTopUp.MissingMedia(library)));
            return;
        }
        await boards.SaveAsync(filled.Validated());
        await documents.WriteAsync(DeckPlanTopUp.SettingKey, DeckPlanTopUp.Version);
        log.LogInformation("Tab-Bord: die Spieltags-Belegung des Streamdeck XL steht");
    }

    private async Task<IReadOnlySet<string>> FormerMarkersAsync()
    {
        var present = new HashSet<string>();
        foreach (var upgrade in TabBoardUpgrades.All)
            if (await documents.ReadAsync(upgrade.FormerKey) is not null) present.Add(upgrade.FormerKey);
        return present;
    }
}
