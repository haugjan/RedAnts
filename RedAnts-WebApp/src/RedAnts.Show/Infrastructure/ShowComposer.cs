using RedAnts.Show.Features.Spotify.Infrastructure;
using RedAnts.Show.Features.Spotify;
using RedAnts.Show.Features;
using RedAnts.Show.Features.Admin;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.Agents.Infrastructure;
using RedAnts.Show.Features.Board;
using RedAnts.Show.Features.Games;
using RedAnts.Show.Features.Games.Infrastructure;
using RedAnts.Show.Features.Halls;
using RedAnts.Show.Features.Halls.Infrastructure;
using RedAnts.Show.Features.Animations;
using RedAnts.Show.Features.Animations.Infrastructure;
using RedAnts.Show.Features.LedMedia;
using RedAnts.Show.Features.LedMedia.Infrastructure;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.Music.Infrastructure;
using RedAnts.Show.Features.Players;
using RedAnts.Show.Features.Players.Infrastructure;
using RedAnts.Show.Features.Sounds;
using RedAnts.Show.Features.Setup;
using RedAnts.Show.Features.Setup.Infrastructure;
using RedAnts.Show.Features.Sounds.Infrastructure;
using RedAnts.Show.Features.TabBoards;
using RedAnts.Show.Features.TabBoards.Infrastructure;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Infrastructure.Manifest;

namespace RedAnts.Show.Infrastructure;

public sealed class ShowComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.AddComponent<ShowMigrationComponent>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, Content.ShowExampleSeeder>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, Content.TabBoardSeeder>();
        builder.Services.AddSingleton<ShowDatabase>();
        builder.Services.AddSingleton<ShowDocuments>();
        builder.Services.AddSingleton<IHallRepository, HallRepository>();
        builder.Services.AddSingleton<IHallReader, HallReader>();
        builder.Services.AddSingleton<IGameRepository, GameRepository>();
        builder.Services.AddSingleton<IGameReader, GameReader>();
        builder.Services.AddSingleton<ISwissUnihockeyGames, SwissUnihockeyGames>();
        builder.Services.AddScoped<IMusicLibrary, DJMusicLibrary>();
        builder.Services.AddSingleton<IShowSetup, ShowSetupRepository>();
        builder.Services.AddSingleton<IShowSetupDefaults, SeededShowSetup>();
        builder.Services.AddSingleton<ITabBoardRepository, TabBoardRepository>();
        builder.Services.AddSingleton<IRosterRepository, RosterRepository>();
        builder.Services.AddScoped<IRosterMedia, UmbracoRosterMedia>();
        builder.Services.AddSingleton<ILedMediaRepository, LedMediaRepository>();
        builder.Services.AddScoped<ILedMediaFiles, UmbracoLedMediaFiles>();
        builder.Services.AddSingleton<IAnimationTemplateRepository, AnimationTemplateRepository>();
        builder.Services.AddSingleton<IAnimationTemplateDefaults, EmbeddedAnimationTemplates>();
        builder.Services.AddSingleton<IAgentConnections, AgentConnections>();
        builder.Services.AddSingleton<IAgentReports, AgentReports>();
        builder.Services.AddSingleton<IAgentChannel, AgentChannel>();
        builder.Services.AddScoped<AgentPayloadBuilder>();
        builder.Services.AddScoped<IAgentPush, AgentPush>();
        builder.Services.AddSingleton<IPackageManifestReader, ShowAdminManifestReader>();
        builder.Services.AddScoped<ShowAdminState>();
        builder.Services.AddSingleton<IDJProfiles, DJProfileRepository>();
        builder.Services.AddSingleton<IDJSettings, DJSettingsRepository>();
        builder.Services.AddSingleton<IDJSoundUploader, DJSoundUploader>();
        builder.Services.AddSingleton<DJSpotifyAccount>();
        builder.Services.AddSingleton<IDJSpotifyAccount>(sp => sp.GetRequiredService<DJSpotifyAccount>());
        builder.Services.AddSingleton<IDJSpotifySearch, DJSpotifySearch>();
        builder.Services.AddShowFeatures();
    }
}
