using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

// Eine Taste wird über ihre Kennung gesucht, und wo zwei Hallen-Bords auseinandergelaufen
// sind, über die Namen, unter denen sie dort schon steht. So entsteht keine zweite Taste
// neben einer, die es längst gibt, und die Belegung findet auch das, was von Hand gebaut
// wurde.
public static class DeckPlanButtons
{
    public static readonly PlannedButton Warmup =
        new(TabBoardPhases.Warmup, "Aufwärmen", "Aufwärmmusik");

    public static readonly PlannedButton Gastro =
        new(TabBoardPhases.Gastro, "Gastro (Win4)", "werbung-gastro-win4", "werbung-gastro", "Gastro Werbung");

    public static readonly PlannedButton Raffle =
        new(TabBoardPhases.Raffle, "Gewinnspiel Werbung");

    public static readonly PlannedButton Sponsors =
        new("sponsorenvideo", "Sponsorenvideo", "Alle Sponsoren (Pause)");

    public static readonly PlannedButton Mobiliar =
        new("mobiliar-unihockey", "Mobiliar Unihockey", "mobiliar", "Jingle Mobiliar");

    public static readonly PlannedButton Waiting =
        new("wartesong-bis-teams-bereit", "Wartesong bis Teams bereit", "wartesong-bis-team-bereit", "Wartesong");

    public static readonly PlannedButton LidlWelcome =
        new(TabBoardPhases.LidlWelcome, "LIDL Welcome", "lidl-werbung", "lidl", "Jingle LIDL Anfang");

    public static readonly PlannedButton Entrance =
        new("einlaufmusik", "Einlaufmusik");

    public static readonly PlannedButton Conjuring =
        new("torbeschwoerung", "Torbeschwörung");

    public static readonly PlannedButton Bully =
        new("bully", "Bully");

    public static readonly PlannedButton Interruption =
        new(TabBoardPhases.Interruption, "Spielunterbruch");

    public static readonly PlannedButton Adverts =
        new("werbeschlaufe", "Werbeschlaufe");

    public static readonly PlannedButton LidlBreak =
        new(TabBoardPhases.LidlBreak, "LIDL Pause", "lidl-pausendurchsage", "Jingle LIDL Pause");

    public static readonly PlannedButton BreakWithRaffle =
        new("pause-mit-gewinnspiel", "1. Pause (mit Gewinnspiel)", "pausenablauf", "1. Pause Ablauf (mit Gewinnspiel)");

    public static readonly PlannedButton BreakWithout =
        new("pause-ohne-gewinnspiel", "Pause (ohne Gewinnspiel)", "1. Pause Ablauf (ohne Gewinnspiel)");

    public static readonly PlannedButton BreakMusic =
        new(TabBoardPhases.BreakMusic, "Musik während Pause", "pausenmusik");

    public static readonly PlannedButton BreakTwoFirst =
        new("zweite-pause-teil-1", "2. Pause (1. Teil)", "2. Pause Ablauf (Teil 1)");

    public static readonly PlannedButton BreakTwoSecond =
        new("zweite-pause-teil-2", "2. Pause (2. Teil)", "2. Pause Ablauf (Teil 2)");

    public static readonly PlannedButton RaffleMusic =
        new("musik-waehrend-gewinnspiel", "Musik während Gewinnspiel");

    public static readonly PlannedButton LidlEnd =
        new(TabBoardPhases.LidlEnd, "LIDL Ende", "lidl-nach-spiel", "Jingle LIDL Ende");

    public static readonly PlannedButton Win =
        new(TabBoardPhases.AfterMusic, "Nach Spiel (Sieg)", "nach-spiel-sieg", "nach-spiel-sieg-red-ants", "Musik nach dem Spiel");

    public static readonly PlannedButton Loss =
        new("nach-dem-spiel-niederlage-red-ants", "Nach Spiel (Niederlage)", "nach-spiel-niederlage");

    // Rot und blau sagen die Seite, aber bei Timeout und Empty Net entscheidet sie, was in den
    // Livestream geht. Darum steht sie auch im Text und nicht nur in der Farbe.
    public static readonly PlannedButton Timeout =
        new(TabBoardPhases.Timeout(true), "Timeout RA", "timeout-heim", "Timeout", "Timeout Red Ants");

    public static readonly PlannedButton TimeoutAway =
        new(TabBoardPhases.Timeout(false), "Timeout Gast", "timeout-gast", "Timeout Gegner");

    public static readonly PlannedButton EmptyNet =
        new(TabBoardPhases.EmptyNet(true), "Empty Net RA", "Empty Net", "Empty Net Red Ants");

    public static readonly PlannedButton EmptyNetAway =
        new(TabBoardPhases.EmptyNet(false), "Empty Net Gast", "Empty Net Gegner");

    public static readonly PlannedButton StartingSix =
        new(TabBoardPhases.StartingSix(true), "Starting Six Red Ants");

    public static readonly PlannedButton StartingSixAway =
        new(TabBoardPhases.StartingSix(false), "Starting Six Gegner");


    public static readonly PlannedButton Goal =
        new(TabBoardPhases.GoalNow(true), "Tor RA", "Tor sofort Red Ants");

    public static readonly PlannedButton GoalAway =
        new(TabBoardPhases.GoalNow(false), "Tor Gast", "Tor sofort Gegner");

    public static readonly PlannedButton Penalty =
        new(TabBoardPhases.PenaltyNow(true), "Strafe RA", "Strafe sofort Red Ants");

    public static readonly PlannedButton PenaltyAway =
        new(TabBoardPhases.PenaltyNow(false), "Strafe Gast", "Strafe sofort Gegner");

    public static PlannedButton GoalOf(bool home) => home ? Goal : GoalAway;

    public static PlannedButton PenaltyOf(bool home) => home ? Penalty : PenaltyAway;

    public static PlannedButton TimeoutOf(bool home) => home ? Timeout : TimeoutAway;

    public static PlannedButton EmptyNetOf(bool home) => home ? EmptyNet : EmptyNetAway;

    public static PlannedButton StartingSixOf(bool home) => home ? StartingSix : StartingSixAway;
}
