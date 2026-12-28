using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Deck;

// Welches Gerät ein Befehl braucht, steht in seinem Namen. Nach dem Präfix zu fragen statt nach
// jedem einzelnen Befehl heisst, dass ein neuer Befehl nicht stillschweigend eine Taste leer
// lässt: «led.schleife» und «led.werbung» hätten genau das getan.
public static class DeckKeys
{
    public static bool Runs(KeyStep step, HallCapabilities offers) =>
        step.Action.StartsWith("musik.", StringComparison.Ordinal) ? offers.Sound
        : step.Action.StartsWith("vmix.", StringComparison.Ordinal) ? offers.Vmix
        : step.Action.StartsWith("led.", StringComparison.Ordinal) ? offers.Led
        : step.Action.StartsWith(Light.LightActions.Prefix, StringComparison.Ordinal) && offers.Light;

    // Eine Befehlsfolge wird angeboten, sobald einer ihrer Befehle etwas tun kann. Eine leere
    // Folge ist eine Taste, die jemand noch füllen will, und bleibt sichtbar.
    public static bool Offered(DeckKey key, HallCapabilities offers) =>
        key.Sequence.Count == 0 || key.Sequence.Any(step => Runs(step, offers));
}
