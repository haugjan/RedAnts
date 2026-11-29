using Microsoft.Extensions.Logging;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;
using RedAnts.Show.Features.Halls;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.TabBoards;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Show.Infrastructure.Content;

public sealed class TabBoardSeeder(
    ITabBoardRepository boards,
    IHallRepository halls,
    IMusicLibrary music,
    IDJSettings settings,
    ILogger<TabBoardSeeder> log) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken stop)
    {
        try
        {
            var current = await boards.GetAsync();
            if (current.IsEmpty)
            {
                var known = new Dictionary<string, Hall>(StringComparer.OrdinalIgnoreCase);
                foreach (var id in TabBoardStart.VenueSources.SelectMany(source => source.Halls))
                    if (await halls.GetByIdAsync(id) is { } hall) known[id] = hall;
                var library = (await music.AllAsync()).Select(m => (m.Id, m.Display)).ToList();
                var board = TabBoardUpgrades.LedPlayerButtons(TabBoardUpgrades.MusicOnSmallDeck(TabBoardStart.Build(DefaultDecks.All, known, library))).Validated();
                await boards.SaveAsync(board);
                await settings.SetAsync(TabBoardUpgrades.MusicDeckKey, DateTimeOffset.UtcNow.ToString("O"));
                await settings.SetAsync(TabBoardUpgrades.LedPlayerKeysKey, DateTimeOffset.UtcNow.ToString("O"));
                await settings.SetAsync(TabBoardUpgrades.NoiseKeyKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord angelegt: {Venues} Hallen, {Leagues} Ligen, {Buttons} Buttons",
                    board.Venues.Count, board.Leagues.Count, board.Buttons.Count);
                return;
            }
            await settings.LoadAsync();
            if (settings.Get(TabBoardUpgrades.MusicDeckKey) is null)
            {
                current = TabBoardUpgrades.MusicOnSmallDeck(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.MusicDeckKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Musiksteuerung und Zurücksetzen liegen jetzt auf dem kleinen Deck");
            }
            // Each run adds only the buttons that are still missing; a later key reruns it for buttons added since.
            foreach (var key in new[] { TabBoardUpgrades.LedPlayerKeysKey, TabBoardUpgrades.NoiseKeyKey })
            {
                if (settings.Get(key) is not null) continue;
                current = TabBoardUpgrades.LedPlayerButtons(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(key, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Buttons für Big Save, Kadervorstellung und Make Some Noise stehen bereit");
            }
        }
        catch (Exception e)
        {
            log.LogWarning("Tab-Bord konnte nicht angelegt oder angepasst werden: {Message}", e.Message);
        }
    }
}
