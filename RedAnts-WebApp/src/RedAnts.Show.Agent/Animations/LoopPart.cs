using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Ein Glied einer Abfolge: ein Medium aus der Mediathek oder eine Animation. Beide landen als
// fertiger Clip auf der Wand, nur der Weg dahin ist ein anderer. Seit die Gastrokarte und das
// Gewinnspiel Animationen sind, muss eine Schlaufe beides mischen können.
public sealed record LoopPart(string Name, LedMediumPayload? Medium, ClipJob? Clip);
