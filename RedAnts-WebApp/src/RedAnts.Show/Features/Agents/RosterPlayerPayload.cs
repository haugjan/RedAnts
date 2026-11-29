namespace RedAnts.Show.Features.Agents;

public sealed record RosterPlayerPayload(
    string Id,
    string FirstName,
    string LastName,
    string? Number,
    string? Portrait,
    IReadOnlyList<string> Sponsors,
    string? Team);
