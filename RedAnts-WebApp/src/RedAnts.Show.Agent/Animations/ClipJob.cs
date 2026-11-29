namespace RedAnts.Show.Agent.Animations;

public sealed record ClipJob(
    string Key,
    string Clip,
    string Penalty,
    string Side,
    int Number,
    string FirstName,
    string LastName,
    string? Photo,
    IReadOnlyList<string> Sponsors,
    string Club,
    string? Logo)
{
    public string Label => $"{Clip}{(Penalty.Length > 0 ? " " + Penalty : "")} #{Number} {FirstName} {LastName}".Trim();
}
