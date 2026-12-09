namespace RedAnts.Ticketing.Domain.Sales;

public sealed class EventTicket
{
    public int Id { get; private set; }
    public Guid Uuid { get; private set; }
    public int EventId { get; private set; }
    public TicketCategory Category { get; private set; }
    public int? TierId { get; private set; }
    public decimal Price { get; private set; }
    public int? OrderId { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public bool Redeemed { get; private set; }
    public Buyer? Buyer { get; private set; }
    public string? CreatedByName { get; private set; }
    public string? CreatedByEmail { get; private set; }
    public int? BundleId { get; private set; }
    public TicketType? OriginType { get; private set; }
    public Guid? OriginCardUuid { get; private set; }
    public CardHolder? Holder { get; private set; }

    private EventTicket(int id, Guid uuid, int eventId, TicketCategory category, int? tierId, decimal price,
        int? orderId, TicketStatus status, DateTimeOffset createdAt, bool redeemed, Buyer? buyer,
        string? createdByName, string? createdByEmail, int? bundleId, TicketType? originType, Guid? originCardUuid,
        CardHolder? holder)
    {
        Id = id;
        Uuid = uuid;
        EventId = eventId;
        Category = category;
        TierId = tierId;
        Price = price;
        OrderId = orderId;
        Status = status;
        CreatedAt = createdAt;
        Redeemed = redeemed;
        Buyer = buyer;
        CreatedByName = createdByName;
        CreatedByEmail = createdByEmail;
        BundleId = bundleId;
        OriginType = originType;
        OriginCardUuid = originCardUuid;
        Holder = holder;
    }

    public static EventTicket Create(int eventId, TicketCategory category, decimal price, int? orderId,
        Buyer? buyer = null, string? createdByName = null, string? createdByEmail = null, int? tierId = null,
        TicketType? originType = null, Guid? originCardUuid = null, TimeProvider? time = null)
    {
        if (eventId <= 0) throw new DomainException("Ein Anlass muss zugewiesen sein.");
        if (price < 0) throw new DomainException("Preis darf nicht negativ sein.");
        return new EventTicket(0, Guid.NewGuid(), eventId, category, tierId, decimal.Round(price, 2),
            orderId, TicketStatus.Valid, SwissTime.TimestampOf(time), false, buyer, Clean(createdByName), Clean(createdByEmail),
            null, originType, originCardUuid, null);
    }

    public static EventTicket CreateForBundle(int eventId, TicketCategory category, int bundleId,
        string? createdByName = null, string? createdByEmail = null, int? tierId = null, int? orderId = null,
        decimal price = 0m, TimeProvider? time = null)
    {
        if (eventId <= 0) throw new DomainException("Ein Anlass muss zugewiesen sein.");
        if (bundleId <= 0) throw new DomainException("Ein Bundle muss zugewiesen sein.");
        if (price < 0) throw new DomainException("Preis darf nicht negativ sein.");
        return new EventTicket(0, Guid.NewGuid(), eventId, category, tierId, decimal.Round(price, 2), orderId,
            TicketStatus.Valid, SwissTime.TimestampOf(time), false, null, Clean(createdByName), Clean(createdByEmail),
            bundleId, null, null, null);
    }

    public static EventTicket FromPersistence(int id, Guid uuid, int eventId, TicketCategory category,
        decimal price, int? orderId, TicketStatus status, DateTimeOffset createdAt, bool redeemed,
        Buyer? buyer = null, string? createdByName = null, string? createdByEmail = null, int? bundleId = null,
        int? tierId = null, TicketType? originType = null, Guid? originCardUuid = null, CardHolder? holder = null) =>
        new(id, uuid, eventId, category, tierId, price, orderId, status, createdAt, redeemed, buyer,
            Clean(createdByName), Clean(createdByEmail), bundleId, originType, originCardUuid, holder);

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public void Redeem()
    {
        if (Status != TicketStatus.Valid) throw new DomainException("Ticket ist ungültig.");
        Redeemed = true;
    }
}
