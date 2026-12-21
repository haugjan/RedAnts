using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Every hall names the two overlays differently, so the names belong to the hall and are set in
// the admin. What the agent carries itself is only the fallback for a hall that has none yet.
internal static class NdiNames
{
    public static string Machine(HallDevices hall, AgentConfig config) => Either(hall.NdiMachine, config.NdiMachine);

    public static string Wall(HallDevices hall, AgentConfig config) => Either(hall.NdiSource, config.NdiSource);

    public static string Band(HallDevices hall, AgentConfig config) => Either(hall.NdiBandSource, config.NdiBandSource);

    static string Either(string hall, string fallback) => hall.Trim() is { Length: > 0 } named ? named : fallback;
}
