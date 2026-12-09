using RedAnts.Ticketing.Domain.Sales;

namespace RedAnts.Ticketing.Features.FlexTickets;

public static class CreateFlexBundle
{
    public sealed record Command(int SeasonId, TicketCategory Category, string Reference, int Quantity,
        string? CreatedByName, string? CreatedByEmail, int? OrderId, decimal UnitPrice = 0m);

    public sealed class Handler(IFlexTicketBundleRepository bundles)
    {
        public async Task<int> HandleAsync(Command command)
        {
            var reference = FlexBundleReference.Clean(command.Reference);
            if (command.Quantity < 1) throw new DomainException("Menge muss mindestens 1 sein.");
            if (command.UnitPrice < 0) throw new DomainException("Der Preis darf nicht negativ sein.");
            await FlexBundleReference.RequireFreeAsync(bundles, command.SeasonId, reference);
            return await bundles.CreateAsync(command.SeasonId, command.Category, reference, command.Quantity,
                command.CreatedByName, command.CreatedByEmail, command.OrderId, command.UnitPrice);
        }
    }
}

internal static class FlexBundleReference
{
    public static string Clean(string? reference)
    {
        var value = (reference ?? "").Trim();
        if (value.Length == 0) throw new DomainException("Bitte ein Bundle angeben.");
        if (value.Length > FlexTicketBundle.ReferenceMaxLength)
            throw new DomainException($"Das Bundle darf höchstens {FlexTicketBundle.ReferenceMaxLength} Zeichen lang sein.");
        return value;
    }

    public static async Task RequireFreeAsync(IFlexTicketBundleRepository bundles, int seasonId, string reference)
    {
        if (await bundles.ReferenceExistsAsync(seasonId, reference))
            throw new DomainException($"Das Bundle „{reference}“ ist in dieser Saison bereits vergeben.");
    }
}
