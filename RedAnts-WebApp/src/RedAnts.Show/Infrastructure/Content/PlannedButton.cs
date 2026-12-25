using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

// Eine Taste der Spieltags-Belegung: unter welcher Kennung sie angelegt wird, wie sie heissen
// soll, und unter welchen Kennungen oder Namen sie auf einem gewachsenen Bord schon steht.
// Zwei Hallen-Bords laufen mit der Zeit auseinander, und eine zweite Taste neben einer, die es
// längst gibt, wäre schlimmer als keine.
public sealed record PlannedButton(string Id, string Label, params string[] AlsoKnownAs)
{
    public BoardButton? In(IEnumerable<BoardButton> buttons)
    {
        var all = buttons as IReadOnlyList<BoardButton> ?? buttons.ToList();
        return ById(all, Id)
            ?? AlsoKnownAs.Select(name => ById(all, name)).FirstOrDefault(found => found is not null)
            ?? ByLabel(all, Label)
            ?? AlsoKnownAs.Select(name => ByLabel(all, name)).FirstOrDefault(found => found is not null);
    }

    static BoardButton? ById(IReadOnlyList<BoardButton> buttons, string id) =>
        buttons.FirstOrDefault(b => b.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    static BoardButton? ByLabel(IReadOnlyList<BoardButton> buttons, string label) =>
        buttons.FirstOrDefault(b => b.Label.Equals(label, StringComparison.OrdinalIgnoreCase));
}
