namespace RedAnts.Show.Agent.Animations;

public static class ClipKinds
{
    public const string Goal = "tor";
    public const string Assist = "assist";
    public const string GoalAgainst = "gegentor";
    public const string PenaltyHome = "strafe-heim";
    public const string PenaltyAway = "strafe-gast";
    public const string SixHome = "six-heim";
    public const string SixAway = "six-gast";
    public const string BestHome = "bp-heim";
    public const string BestAway = "bp-gast";
    public const string SquadHome = "kader-heim";
    public const string SquadAway = "kader-gast";

    public static readonly string[] Penalties = ["2", "22", "10", "match"];

    public const string DefaultPenalty = "2";

    public static IEnumerable<(string Clip, string Penalty)> For(bool home)
    {
        yield return (home ? Goal : GoalAgainst, "");
        if (home) yield return (Assist, "");
        foreach (var penalty in Penalties) yield return (home ? PenaltyHome : PenaltyAway, penalty);
        yield return (home ? SixHome : SixAway, "");
        yield return (home ? BestHome : BestAway, "");
        yield return (home ? SquadHome : SquadAway, "");
    }

    public static (string Clip, string Penalty)? Of(string occasion, bool home, string penalty)
    {
        var known = Penalties.Contains(penalty) ? penalty : DefaultPenalty;
        return occasion.ToLowerInvariant() switch
        {
            "goal" => (home ? Goal : GoalAgainst, ""),
            "assist" => home ? (Assist, "") : null,
            "penalty" => (home ? PenaltyHome : PenaltyAway, known),
            "bestplayer" => (home ? BestHome : BestAway, ""),
            "starting6" => (home ? SixHome : SixAway, ""),
            "kader" => (home ? SquadHome : SquadAway, ""),
            var position when int.TryParse(position, out _) => (home ? SixHome : SixAway, ""),
            _ => null,
        };
    }
}
