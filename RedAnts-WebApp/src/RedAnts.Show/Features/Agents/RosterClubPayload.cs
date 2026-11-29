namespace RedAnts.Show.Features.Agents;

public sealed record RosterClubPayload(string Id, string Name, string? Logo, bool IsHome, IReadOnlyList<RosterPlayerPayload> Players);
