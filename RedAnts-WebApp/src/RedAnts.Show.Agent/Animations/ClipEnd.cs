namespace RedAnts.Show.Agent.Animations;

// Was die Wand nach einer Animation zeigt. Die Vorlage sagt es mit <meta name="end">, nicht der
// Agent: ein Tor soll laufen, bis der Bediener etwas anderes wählt, eine Kadervorstellung soll
// stehenbleiben, und was nichts sagt, geht nach ein paar Sekunden auf das Spielbild zurück.
public static class ClipEnd
{
    public const string Back = "zurueck";

    public const string Hold = "stehen";

    public const string Loop = "schlaufe";

    public static string Of(string value) => value.Trim().ToLowerInvariant() switch
    {
        "schlaufe" or "loop" or "endlos" => Loop,
        "stehen" or "hold" or "bleiben" or "stehend" => Hold,
        _ => Back,
    };
}
