using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;

namespace RedAnts.Show.Infrastructure.Content;

public static class PauseKeyTopUp
{
    public const string SettingKey = "Show:TabBoard:PauseKey";
    public const string Version = "1-pause";

    public const string Label = "Pause";
    public const string MusicName = "Pausenmusik";

    // The media by the name they carry in the backoffice, each with the length of what it shows:
    // every LED step reports back when the film starts, not when it ends, so the wait is set by hand.
    public static readonly IReadOnlyList<(string Medium, int Ms)> OneAfterAnother =
        [("LIDL", 15000), ("Gastro", 25000), ("Gewinnspiel", 66000)];

    public static readonly IReadOnlyList<string> Loop = ["Update", "Kempa", "Ochsner"];

    public static TabBoard? Fill(TabBoard board, LedMediaLibrary media, IReadOnlyList<MusicItem> music)
    {
        if (board.Buttons.Any(button => button.Label.Equals(Label, StringComparison.OrdinalIgnoreCase))) return null;

        var steps = new List<KeyStep>();
        foreach (var (name, ms) in OneAfterAnother)
        {
            if (Named(media, name) is not { } medium) return null;
            steps.Add(new KeyStep(KeyActions.LedMedium, KeyActions.MediumPrefix + medium.Id));
            steps.Add(new KeyStep(KeyActions.Wait, Ms: ms));
        }

        var loop = Loop.Select(name => Named(media, name)).OfType<LedMedium>().Select(medium => medium.Id).ToList();
        if (loop.Count != Loop.Count) return null;
        steps.Add(new KeyStep(KeyActions.LedLoop, KeyActions.LoopTarget(loop), KeyActions.LoopHoldMs));

        if (BreakMusic(music) is { } track) steps.Add(new KeyStep(KeyActions.MusicPlay, track.Id));

        var button = new BoardButton(
            ButtonIds.Next(Label, board.Buttons.Select(b => b.Id)),
            Label,
            "#7a0b0f",
            new ButtonAction(KeyKinds.Steps, Steps: steps),
            Category: TabBoardStart.Categories.Break);
        return board with { Buttons = board.Buttons.Append(button).ToList() };
    }

    private static MusicItem? BreakMusic(IReadOnlyList<MusicItem> music) =>
        music.FirstOrDefault(item => item.Name.Equals(MusicName, StringComparison.OrdinalIgnoreCase))
        ?? music.FirstOrDefault(item => item.Display.Contains(MusicName, StringComparison.OrdinalIgnoreCase));

    private static LedMedium? Named(LedMediaLibrary media, string name) =>
        media.Items.FirstOrDefault(medium => medium.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
