namespace RedAnts.Ticketing.Features.Tickets;

public sealed record MatchTicketPage(string CategoryLabel, string PriceText, string TicketRef, byte[] QrPng);

public sealed record MatchTicketPdfModel(
    string Kicker,
    string HomeTeam,
    string Opponent,
    string DateText,
    string? TimeText,
    string? VenueName,
    string SeatText,
    byte[]? HomeLogo,
    byte[]? AwayLogo,
    IReadOnlyList<MatchTicketPage> Pages);

public interface IMatchTicketPdf
{
    byte[] Render(MatchTicketPdfModel model);
}
