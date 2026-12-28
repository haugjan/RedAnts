namespace RedAnts.Show.Domain;

// Die Befehle für das Licht stehen neben KeyActions in einer eigenen Klasse, damit Deck.cs nicht
// weiter wächst. Ein Schritt «licht.befehl» trägt im Text einen Befehl der grandMA3-Kommandozeile,
// etwa Go+ Sequence "Tor"; welche Sequenzen es gibt, legt der Lichttechniker in grandMA3 fest.
// «licht.grund» schickt das Grundlicht der Halle, denselben Befehl wie PANIC.
public static class LightActions
{
    public const string Prefix = "licht.";
    public const string Command = "licht.befehl";
    public const string Reset = "licht.grund";

    public static string Label(string action) => action switch
    {
        Command => "Licht: grandMA3-Befehl",
        Reset => "Licht: Grundlicht",
        _ => action,
    };
}
