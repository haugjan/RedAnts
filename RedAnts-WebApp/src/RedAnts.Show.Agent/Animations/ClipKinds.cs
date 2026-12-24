namespace RedAnts.Show.Agent.Animations;

public static class ClipKinds
{
    // Zwei Tasten je Anlass: die erste faellt im Moment des Ereignisses und zeigt noch
    // niemanden, die zweite kommt mit dem Speaker und stellt die Spielerin vor.
    public const string Goal = "tor";

    public const string GoalHome = "tor-heim";
    public const string Assist = "assist";

    public const string AssistAway = "assist-gast";
    public const string GoalAgainst = "gegentor";
    public const string PenaltyHome = "strafe-heim";
    public const string PenaltyAway = "strafe-gast";
    public const string SixHome = "six-heim";
    public const string SixAway = "six-gast";
    public const string BestHome = "bp-heim";
    public const string BestAway = "bp-gast";
    public const string SquadHome = "kader-heim";
    public const string SquadAway = "kader-gast";
    public const string BigSave = "bigsave";
    public const string OwnGoal = "eigentor";

    // Die Werbung laeuft waehrend des Spiels: eine Spielerin, ihre Sponsoren, acht Sekunden.
    public const string Advert = "werbung";

    public const string Powerplay = "powerplay";

    public const string Boxplay = "boxplay";

    public const string BigSaveEvent = "bigsave";
    public const string OwnGoalEvent = "owngoal";

    public static readonly string[] Penalties = ["2", "22", "10", "match"];

    public const string DefaultPenalty = "2";

    public static IEnumerable<(string Clip, string Penalty)> For(bool home, bool goalie = true)
    {
        yield return (home ? GoalHome : GoalAgainst, "");
        yield return (home ? Assist : AssistAway, "");
        foreach (var penalty in Penalties) yield return (home ? PenaltyHome : PenaltyAway, penalty);
        yield return (home ? SixHome : SixAway, "");
        yield return (home ? BestHome : BestAway, "");
        yield return (home ? SquadHome : SquadAway, "");
        if (home) yield return (Advert, "");
        if (home && goalie) yield return (BigSave, "");
    }

    static readonly string[] Urgent = [Goal, GoalHome, GoalAgainst, Assist, AssistAway, Powerplay, Boxplay, SixHome, SixAway, SquadHome, SquadAway, BigSave, OwnGoal];

    public static int Priority(string clip, string penalty) =>
        Urgent.Contains(clip) || (clip is PenaltyHome or PenaltyAway && penalty == DefaultPenalty) ? 0 : 1;

    // Clips that belong to the team, not to a player: one per team instead of one per player.
    // These are what the first key of a pair reaches for, the one pressed in the moment itself.
    public static IEnumerable<string> ForTeam(bool home)
    {
        if (!home) { yield return Powerplay; yield break; }
        yield return Goal;
        yield return OwnGoal;
        yield return Boxplay;
    }

    // team sagt, welche der beiden Tasten fragt. Ohne Spielerin zeigt ein Tor die Vorlage
    // «Tor» und eine Strafe die Ankuendigung, die daraus folgt: unsere Strafe ist Boxplay,
    // ihre ist unser Powerplay. Beim Gegentor gibt es nur eine Vorlage, sie gilt fuer beide.
    public static (string Clip, string Penalty)? Of(string occasion, bool home, string penalty, bool team = false)
    {
        var known = Penalties.Contains(penalty) ? penalty : DefaultPenalty;
        return occasion.ToLowerInvariant() switch
        {
            "goal" => (home ? team ? Goal : GoalHome : GoalAgainst, ""),
            "assist" => (home ? Assist : AssistAway, ""),
            "penalty" when team => (home ? Boxplay : Powerplay, ""),
            "penalty" => (home ? PenaltyHome : PenaltyAway, known),
            "bestplayer" => (home ? BestHome : BestAway, ""),
            "starting6" => (home ? SixHome : SixAway, ""),
            "kader" => (home ? SquadHome : SquadAway, ""),
            BigSaveEvent => home ? (BigSave, "") : null,
            OwnGoalEvent => home ? (OwnGoal, "") : null,
            var position when int.TryParse(position, out _) => (home ? SixHome : SixAway, ""),
            _ => null,
        };
    }
}
