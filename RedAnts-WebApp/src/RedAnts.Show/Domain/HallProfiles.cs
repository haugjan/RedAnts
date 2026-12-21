namespace RedAnts.Show.Domain;

// The four halls the club plays in. They are not created or deleted any more, and their screen
// and band measurements stand here rather than in a form: the numbers come from the WIN4
// factsheets, and correcting one is a deploy rather than an evening of typing.
// Only the measurements and the name are kept in step; hosts, ports and everything a hall was
// set up with stay as they are.
public sealed record HallProfile(string Id, string Name, HallDevices Measures, HallCapabilities Offers, bool PlayerAnimations);

public static class HallProfiles
{
    // Dreifachturnhalle: screen 1024 × 576 with the scoreboard visible, band 4 × 2304 × 192.
    public static readonly HallProfile Stratos = new("win4", "WIN4 Stratos",
        new HallDevices(LedWidth: 1024, LedHeight: 576, LedSignalHeight: 576, BandWidth: 2304, BandHeight: 192, BandStrips: 4),
        new HallCapabilities(), PlayerAnimations: true);

    // AXA Arena: screen 1280 × 628 with the scoreboard visible, band 6 × 960 × 90.
    public static readonly HallProfile Axa = new("axa", "WIN4 AXA Arena",
        new HallDevices(LedWidth: 1280, LedHeight: 628, LedSignalHeight: 628, BandWidth: 960, BandHeight: 90, BandStrips: 6),
        new HallCapabilities(), PlayerAnimations: true);

    static readonly HallCapabilities SoundOnly = new(Sound: true, Clock: false, Vmix: false, Led: false, Light: false, Players: false);

    public static readonly HallProfile Oberseen = new("oberseen", "Oberseen", new HallDevices(), SoundOnly, PlayerAnimations: false);

    public static readonly HallProfile Rennweg = new("rennweg-ipad", "Rennweg", new HallDevices(), SoundOnly, PlayerAnimations: false);

    public static readonly IReadOnlyList<HallProfile> All = [Stratos, Axa, Oberseen, Rennweg];

    public static HallProfile? Of(string? id) =>
        id is { Length: > 0 } ? All.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase)) : null;

    // A hall keeps what it was set up with and only follows the profile where the profile decides:
    // its name and the measurements of its two surfaces.
    public static Hall Applied(this HallProfile profile, Hall hall) => hall with
    {
        Name = profile.Name,
        Devices = hall.Devices with
        {
            LedWidth = profile.Measures.LedWidth,
            LedHeight = profile.Measures.LedHeight,
            LedSignalHeight = profile.Measures.LedSignalHeight,
            BandWidth = profile.Measures.BandWidth,
            BandHeight = profile.Measures.BandHeight,
            BandStrips = profile.Measures.BandStrips,
        },
    };

    public static Hall Created(this HallProfile profile) =>
        profile.Applied(Hall.Create(profile.Id, profile.Name)) with
        {
            Offered = profile.Offers,
            PlayerAnimations = profile.PlayerAnimations,
        };
}
