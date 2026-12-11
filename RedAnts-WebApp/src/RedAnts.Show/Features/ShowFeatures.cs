using RedAnts.Show.Features.Spotify;
using RedAnts.Show.Features.Admin;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.Animations;
using RedAnts.Show.Features.Board;
using RedAnts.Show.Features.Games;
using RedAnts.Show.Features.Halls;
using RedAnts.Show.Features.LedMedia;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Features.Players;
using RedAnts.Show.Features.Setup;
using RedAnts.Show.Features.Sounds;
using RedAnts.Show.Features.TabBoards;

namespace RedAnts.Show.Features;

public static class ShowFeatures
{
    public static IReadOnlyList<Type> Handlers { get; } =
    [
        typeof(GetHalls.Handler),
        typeof(GetHall.Handler),
        typeof(CreateHall.Handler),
        typeof(SaveHall.Handler),
        typeof(RenewAgentKey.Handler),
        typeof(DeleteHall.Handler),
        typeof(SetActiveGame.Handler),
        typeof(GetGames.Handler),
        typeof(GetGame.Handler),
        typeof(GetGameSchedule.Handler),
        typeof(LoadGameFromSwissUnihockey.Handler),
        typeof(ImportGameConfig.Handler),
        typeof(SaveGame.Handler),
        typeof(RecordSpectators.Handler),
        typeof(SaveGameFromAgent.Handler),
        typeof(RegisterAgent.Handler),
        typeof(UnregisterAgent.Handler),
        typeof(RecordAgentReport.Handler),
        typeof(GetAgentPayload.Handler),
        typeof(GetHallStatus.Handler),
        typeof(GetAgentPresence.Handler),
        typeof(PanicHall.Handler),
        typeof(SwitchHallBoard.Handler),
        typeof(GetMusic.Handler),
        typeof(GetMusicLibrary.Handler),
        typeof(SaveMusicEntry.Handler),
        typeof(ImportMusicLibrary.Handler),
        typeof(DeleteMusicEntry.Handler),
        typeof(GetShowSetup.Handler),
        typeof(GetDefaultShowSetup.Handler),
        typeof(GetRoster.Handler),
        typeof(SaveRoster.Handler),
        typeof(GetRosterPictures.Handler),
        typeof(UploadRosterPicture.Handler),
        typeof(ImportRosterPackage.Handler),
        typeof(GetLedMedia.Handler),
        typeof(SaveLedMedia.Handler),
        typeof(UploadLedMedium.Handler),
        typeof(GetAnimationTemplates.Handler),
        typeof(SaveAnimationTemplate.Handler),
        typeof(ResetAnimationTemplate.Handler),
        typeof(GetAnimationPreviewJob.Handler),
        typeof(CheckAgentKey.Handler),
        typeof(SaveShowSetup.Handler),
        typeof(GetTabBoard.Handler),
        typeof(SaveTabBoard.Handler),
        typeof(GetDJProfiles.Handler),
        typeof(SaveDJProfiles.Handler),
        typeof(FindUnusedSounds.Handler),
        typeof(DeleteUnusedSounds.Handler),
        typeof(SetDJSetting.Handler),
        typeof(SearchSpotify.Handler),
        typeof(ImportSpotifyContext.Handler),
        typeof(UploadDJSound.Handler),
        typeof(GetSpotifySettings.Handler),
        typeof(TestSpotifyCredentials.Handler),
        typeof(LookupSpotifyReference.Handler),
        typeof(StartSpotifyConnect.Handler),
        typeof(CompleteSpotifyConnect.Handler),
        typeof(GetSpotifyAccessToken.Handler),
        typeof(DisconnectSpotifyAccount.Handler),
        typeof(DownloadDJSound.Handler),
        typeof(RestoreDJSound.Handler),
        typeof(OpenDJSound.Handler),
    ];

    public static IServiceCollection AddShowFeatures(this IServiceCollection services)
    {
        foreach (var handler in Handlers)
            services.AddScoped(handler);
        return services;
    }
}
