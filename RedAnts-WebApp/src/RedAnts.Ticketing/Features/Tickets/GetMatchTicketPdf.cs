using System.Globalization;
using System.Text.RegularExpressions;
using RedAnts.Ticketing.Domain;
using RedAnts.Ticketing.Features.Catalog;
using RedAnts.Ticketing.Features.Shared;

namespace RedAnts.Ticketing.Features.Tickets;

public static partial class GetMatchTicketPdf
{
    public const string HomeTeam = "Red Ants Rychenberg Winterthur";
    public const string SeatText = "Freie Platzwahl";

    public sealed record Query(int? BundleId, Guid? Uuid);

    public sealed class Handler(
        IMatchTicketReader lines,
        IEventReader events,
        IVenueReader venues,
        ITicketTokens tokens,
        IQrCodeRenderer qr,
        IPublicBaseUrl publicUrl,
        ITeamLogos logos,
        IMatchTicketPdf pdf)
    {
        public async Task<WebTicketPdf?> HandleAsync(Query query)
        {
            var tickets = await lines.ResolveAsync(query.BundleId, query.Uuid);
            if (tickets.Count == 0) return null;

            var match = await events.FindByIdAsync(tickets[0].EventId);
            if (match is null) return null;

            var venue = match.VenueId > 0 ? await venues.FindByIdAsync(match.VenueId) : null;
            var pages = tickets.Select(ticket => new MatchTicketPage(
                ticket.CategoryLabel,
                PriceText(ticket.Price),
                WebTicketResolution.TicketRef(ticket.Uuid),
                qr.RenderPng(publicUrl.TicketUrl(tokens.CreateShort(ticket.Uuid)), 10))).ToList();

            var bytes = pdf.Render(new MatchTicketPdfModel(
                Kicker(match.Competition),
                HomeTeam,
                match.OpponentName,
                DateText(match.Date),
                match.TimeUnknown ? null : match.StartTime.ToString("HH:mm", Swiss),
                VenueText(venue),
                SeatText,
                logos.FromMedia(match.HomeTeamLogoUrl) ?? logos.ClubLogo(),
                logos.FromMedia(match.AwayTeamLogoUrl),
                pages));

            var name = query.Uuid is { } single ? WebTicketResolution.TicketRef(single).ToLowerInvariant() : $"bundle-{query.BundleId}";
            return new WebTicketPdf(bytes, $"redants-tickets-{name}.pdf");
        }
    }

    private static readonly CultureInfo Swiss = CultureInfo.GetCultureInfo("de-CH");

    public static string Kicker(string? competition) =>
        string.IsNullOrWhiteSpace(competition) ? "HEIMSPIEL" : $"HEIMSPIEL|{competition.Trim()}";

    public static string PriceText(decimal price) =>
        price <= 0 ? "Gratis" : $"CHF {MoneyFormat.Chf(price)}";

    public static string DateText(DateOnly date) =>
        $"{date.ToString("ddd", Swiss)}. {date.ToString("d. MMM yyyy", Swiss)}";

    public static string? VenueText(Venue? venue)
    {
        if (venue is null) return null;
        var town = Town(venue.Address);
        return town is null ? venue.Name : $"{venue.Name}, {town}";
    }

    private static string? Town(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var match = TownLine().Match(address);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    [GeneratedRegex(@"^\s*\d{4}\s+(\S.*?)\s*$", RegexOptions.Multiline)]
    private static partial Regex TownLine();
}
