using Microsoft.Extensions.Logging;
using RedAnts.Show.Domain;
using RedAnts.Show.Features.Admin;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.TabBoards;
using RedAnts.Show.Features.TabBoards.Infrastructure;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace RedAnts.Show.Infrastructure.Content;

public sealed class TabBoardSeeder(
    ITabBoardRepository boards,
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
                var library = (await music.AllAsync()).Select(m => (m.Id, m.Display)).ToList();
                var board = TabBoardUpgrades.SoundDeck(TabBoardUpgrades.NoiseAsMedium(TabBoardUpgrades.LedPlayerButtons(TabBoardUpgrades.MusicOnSmallDeck(TabBoardStart.Build(DefaultDecks.All, library))))).Validated();
                await boards.SaveAsync(board);
                foreach (var key in new[]
                {
                    TabBoardUpgrades.MusicDeckKey, TabBoardUpgrades.LedPlayerKeysKey, TabBoardUpgrades.SquadAwayKey,
                    TabBoardUpgrades.NoiseMediumKey, TabBoardUpgrades.SoundDeckKey, TabBoardPerDeckLayouts.Key,
                })
                    await settings.SetAsync(key, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord angelegt: {Leagues} Ligen, {Buttons} Buttons, {Decks} Decks",
                    board.Leagues.Count, board.Buttons.Count, board.Decks.Count);
                return;
            }
            await settings.LoadAsync();
            if (settings.Get(TabBoardPerDeckLayouts.Key) is null)
            {
                var former = settings.Get(TabBoardRepository.Key);
                if (former is { Length: > 0 }) await settings.SetAsync(TabBoardPerDeckLayouts.BackupKey, former);
                current = TabBoardPerDeckLayouts.From(current, former).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardPerDeckLayouts.Key, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: jedes Deck hat jetzt seine eigene Belegung pro Tab");
            }
            if (settings.Get(TabBoardUpgrades.MusicDeckKey) is null)
            {
                current = TabBoardUpgrades.MusicOnSmallDeck(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.MusicDeckKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Musiksteuerung und Zurücksetzen liegen jetzt auf dem kleinen Deck");
            }
            if (settings.Get(TabBoardUpgrades.LedPlayerKeysKey) is null)
            {
                current = TabBoardUpgrades.LedPlayerButtons(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.LedPlayerKeysKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Buttons für Big Save und Kadervorstellung stehen bereit");
            }
            if (settings.Get(TabBoardUpgrades.SquadAwayKey) is null)
            {
                current = TabBoardUpgrades.LedPlayerButtons(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.SquadAwayKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Button für die Kadervorstellung der Gäste steht bereit");
            }
            if (settings.Get(TabBoardUpgrades.NoiseMediumKey) is null)
            {
                current = TabBoardUpgrades.NoiseAsMedium(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.NoiseMediumKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: Make Some Noise zeigt das LED-Medium gleichen Namens");
            }
            if (settings.Get(TabBoardUpgrades.SoundDeckKey) is null)
            {
                current = TabBoardUpgrades.SoundDeck(current).Validated();
                await boards.SaveAsync(current);
                await settings.SetAsync(TabBoardUpgrades.SoundDeckKey, DateTimeOffset.UtcNow.ToString("O"));
                log.LogInformation("Tab-Bord: das Deck «Streamdeck XL nur Sound» steht bereit");
            }
        }
        catch (Exception e)
        {
            log.LogWarning("Tab-Bord konnte nicht angelegt oder angepasst werden: {Message}", e.Message);
        }
    }
}
