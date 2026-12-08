namespace RedAnts.Ticketing.Domain.Sales;

public enum CartLineKind
{
    EventTicket,
    SeasonPass
}

public sealed record CartAddOn(int Id, string Label, Money Price, int SeasonId, string SeasonName, bool RequiresMobileNumber = false);

public sealed record ConversionOrigin(TicketType CardType, Guid CardUuid, string Label, int Category, int Cap);

public sealed record ComboPartner(int EventId, string EventName, int TierId, Money Price);

public sealed record TicketAllocation(int EventId, string EventName, int TierId, string CategoryName, Money UnitPrice,
    int Quantity, bool IsConversion);

public sealed class CartLine
{
    public CartLineKind Kind { get; }
    public int EventId { get; }
    public int SeasonId { get; }
    public string EventName { get; private set; }
    public int TierId { get; }
    public string CategoryName { get; private set; }
    public string StandardCategoryName { get; private set; }
    public Money UnitPrice { get; private set; }
    public int Quantity { get; internal set; }
    public IReadOnlyList<CartAddOn> AddOns { get; private set; }
    public ConversionOrigin? Origin { get; private set; }
    public ComboPartner? Combo { get; private set; }

    internal CartLine(CartLineKind kind, int eventId, int seasonId, string eventName, int tierId, string categoryName,
        string standardCategoryName, Money unitPrice, int quantity, IReadOnlyList<CartAddOn> addOns, ConversionOrigin? origin,
        ComboPartner? combo = null)
    {
        Kind = kind;
        EventId = eventId;
        SeasonId = seasonId;
        EventName = eventName;
        TierId = tierId;
        CategoryName = categoryName;
        StandardCategoryName = standardCategoryName;
        UnitPrice = unitPrice;
        Quantity = quantity;
        AddOns = addOns;
        Origin = origin;
        Combo = combo;
    }

    public static CartLine FromPersistence(CartLineKind kind, int eventId, int seasonId, string eventName, int tierId,
        string categoryName, string standardCategoryName, Money unitPrice, int quantity,
        IReadOnlyList<CartAddOn>? addOns = null, ConversionOrigin? origin = null, ComboPartner? combo = null) =>
        new(kind, eventId, seasonId, eventName ?? "", tierId, categoryName ?? "", standardCategoryName ?? "",
            unitPrice, Math.Max(1, quantity), addOns ?? [], origin, combo);

    public bool IsConversion => Origin is not null;
    public bool IsCombo => Combo is not null;
    public int OriginCap => Origin?.Cap ?? 0;
    public string? OriginLabel => Origin?.Label;
    public int RefId => Kind == CartLineKind.SeasonPass ? SeasonId : EventId;
    public string AddOnKey => AddOns.Count == 0 ? "" : string.Join("-", AddOns.Select(a => a.Id).OrderBy(x => x));
    public string Key => $"{(int)Kind}:{RefId}:{TierId}:{AddOnKey}" + (Origin is null ? "" : ":" + Origin.CardUuid)
                         + (Combo is null ? "" : ":k" + Combo.EventId);

    public IReadOnlyList<TicketAllocation> Allocations()
    {
        if (Kind != CartLineKind.EventTicket) return [];
        if (Combo is not { } combo)
            return [new TicketAllocation(EventId, EventName, TierId, CategoryName, UnitPrice, Quantity, IsConversion)];
        return
        [
            new TicketAllocation(EventId, EventName, TierId, CategoryName, UnitPrice - combo.Price, Quantity, false),
            new TicketAllocation(combo.EventId, combo.EventName, combo.TierId, CategoryName, combo.Price, Quantity, false)
        ];
    }
    public Money AddOnTotal => Money.Sum(AddOns.Select(a => a.Price));
    public Money LineTotal => AddOns.Count == 0
        ? UnitPrice.Times(Quantity)
        : (UnitPrice + AddOnTotal).Times(Quantity);

    internal void Refresh(string eventName, string categoryName, string standardCategoryName, Money unitPrice)
    {
        EventName = eventName;
        CategoryName = categoryName;
        StandardCategoryName = standardCategoryName;
        UnitPrice = unitPrice;
    }

    internal void ReplaceAddOns(IReadOnlyList<CartAddOn> addOns) => AddOns = addOns;

    internal void RefreshCombo(ComboPartner? combo) => Combo = combo;

    internal void RefreshOrigin(ConversionOrigin origin) => Origin = origin;
}

public sealed record TierDemand(int TierId, int Quantity, bool IsConversion = false);

public sealed record CheckoutContext(IReadOnlySet<int> FullEvents, IReadOnlySet<int> ConversionOnlyEvents, bool Express)
{
    public static CheckoutContext None { get; } = new(new HashSet<int>(), new HashSet<int>(), false);
}

public static class ConversionDenied
{
    public sealed record EventSoldOut() : CheckResult.Denied.Reason(
        "Für diesen Anlass sind keine Tickets mehr verfügbar (Kontingent ausgeschöpft).");

    public sealed record CardExhausted() : CheckResult.Denied.Reason(
        "Für diese Karte sind bereits alle Umwandlungen im Warenkorb.");
}

public static class CheckoutDenied
{
    public sealed record CartEmpty() : CheckResult.Denied.Reason("Der Warenkorb ist leer.");

    public sealed record VenueFull() : CheckResult.Denied.Reason(
        "Abendkasse geschlossen: Die Halle ist voll. Es können keine Tickets mehr gekauft werden.");

    public sealed record ConversionOnly() : CheckResult.Denied.Reason(
        "Für einen Anlass im Warenkorb sind normale Ticketkäufe nicht möglich (nur Kartenumwandlung). Bitte das betroffene Ticket entfernen.");

    public sealed record ExpressUnavailable() : CheckResult.Denied.Reason(
        "Für diesen Warenkorb ist die Expresskasse nicht möglich.");
}

public sealed class Cart
{
    public const int MaxQuantityPerLine = 50;
    public static Money ExpressLimit { get; } = Money.Chf(50m);

    private readonly List<CartLine> _items;
    private readonly List<CartAddOn> _orderAddOns;

    private Cart(List<CartLine> items, List<CartAddOn> orderAddOns)
    {
        _items = items;
        _orderAddOns = orderAddOns;
    }

    public static Cart Empty() => new([], []);

    public static Cart FromPersistence(IEnumerable<CartLine> items, IEnumerable<CartAddOn> orderAddOns) =>
        new(items.ToList(), orderAddOns.ToList());

    public IReadOnlyList<CartLine> Items => _items;
    public IReadOnlyList<CartAddOn> OrderAddOns => _orderAddOns;

    public bool IsEmpty => _items.Count == 0 && _orderAddOns.Count == 0;
    public int TotalQuantity => _items.Sum(i => i.Quantity) + _orderAddOns.Count;
    public Money TotalAmount => Money.Sum(_items.Select(i => i.LineTotal).Concat(_orderAddOns.Select(a => a.Price)));
    public bool QualifiesForExpress => !IsEmpty && TotalAmount < ExpressLimit && _items.All(i => i.Kind != CartLineKind.SeasonPass);
    public bool RequiresMobileNumber => _items.SelectMany(i => i.AddOns).Concat(_orderAddOns).Any(a => a.RequiresMobileNumber);
    public IReadOnlyList<int> EventIds => Allocations().Select(a => a.EventId).Distinct().ToList();
    public IReadOnlyList<int> SeasonIds => _items.Where(i => i.Kind == CartLineKind.SeasonPass).Select(i => i.SeasonId).Distinct().ToList();
    public bool HasRegularTicketsFor(int eventId) => Allocations().Any(a => a.EventId == eventId && !a.IsConversion);

    public IReadOnlyList<TicketAllocation> Allocations() => _items.SelectMany(i => i.Allocations()).ToList();

    public CheckResult ConversionBlocker(int eventId, Guid cardUuid, int cap, int? eventRemaining)
    {
        if (eventRemaining is { } remaining && TicketsFor(eventId) >= remaining)
            return CheckResult.Deny(new ConversionDenied.EventSoldOut());
        if (ConversionsFor(eventId, cardUuid) >= Math.Min(cap, MaxQuantityPerLine))
            return CheckResult.Deny(new ConversionDenied.CardExhausted());
        return CheckResult.Allow();
    }

    public CheckResult CheckoutBlocker(CheckoutContext context)
    {
        if (IsEmpty) return CheckResult.Deny(new CheckoutDenied.CartEmpty());
        if (EventIds.Any(context.FullEvents.Contains)) return CheckResult.Deny(new CheckoutDenied.VenueFull());
        if (context.ConversionOnlyEvents.Any(HasRegularTicketsFor)) return CheckResult.Deny(new CheckoutDenied.ConversionOnly());
        if (context.Express && !QualifiesForExpress) return CheckResult.Deny(new CheckoutDenied.ExpressUnavailable());
        return CheckResult.Allow();
    }

    public IReadOnlyList<TierDemand> EventDemand(int eventId) => Allocations()
        .Where(a => a.EventId == eventId)
        .Select(a => new TierDemand(a.TierId, a.Quantity, a.IsConversion))
        .ToList();

    public IReadOnlyList<TierDemand> PassDemand(int seasonId) => _items
        .Where(i => i.Kind == CartLineKind.SeasonPass && i.SeasonId == seasonId)
        .Select(i => new TierDemand(i.TierId, i.Quantity))
        .ToList();

    public void AddEventTickets(int eventId, string eventName, int tierId, string categoryName, string standardCategoryName,
        Money unitPrice, int quantity, ComboPartner? combo = null)
    {
        RequirePositive(quantity);
        if (combo is not null && (combo.EventId == eventId || combo.Price > unitPrice))
            throw new DomainException("Der Partneranlass des Kombitickets ist nicht gültig.");
        var existing = _items.FirstOrDefault(i => i.Kind == CartLineKind.EventTicket && i.EventId == eventId && i.TierId == tierId
                                                  && !i.IsConversion && i.Combo?.EventId == combo?.EventId);
        if (existing is not null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, MaxQuantityPerLine);
            existing.Refresh(eventName, categoryName, standardCategoryName, unitPrice);
            existing.RefreshCombo(combo);
            return;
        }
        _items.Add(new CartLine(CartLineKind.EventTicket, eventId, 0, eventName, tierId, categoryName, standardCategoryName,
            unitPrice, Math.Min(quantity, MaxQuantityPerLine), [], null, combo));
    }

    public void AddSeasonPasses(int seasonId, string seasonName, int tierId, string categoryName, string standardCategoryName,
        Money unitPrice, int quantity, IReadOnlyList<CartAddOn> addOns)
    {
        RequirePositive(quantity);
        var addOnList = (addOns ?? []).ToList();
        var addOnKey = addOnList.Count == 0 ? "" : string.Join("-", addOnList.Select(a => a.Id).OrderBy(x => x));
        var existing = _items.FirstOrDefault(i => i.Kind == CartLineKind.SeasonPass && i.SeasonId == seasonId && i.TierId == tierId && i.AddOnKey == addOnKey);
        if (existing is not null)
        {
            existing.Quantity = Math.Min(existing.Quantity + quantity, MaxQuantityPerLine);
            existing.Refresh(seasonName, categoryName, standardCategoryName, unitPrice);
            existing.ReplaceAddOns(addOnList);
            return;
        }
        _items.Add(new CartLine(CartLineKind.SeasonPass, 0, seasonId, seasonName, tierId, categoryName, standardCategoryName,
            unitPrice, Math.Min(quantity, MaxQuantityPerLine), addOnList, null));
    }

    public int AddConversion(int eventId, string eventName, int seasonId, int tierId, string categoryName, Money unitPrice, ConversionOrigin origin)
    {
        var allowed = Math.Min(origin.Cap, MaxQuantityPerLine);
        var existing = _items.FirstOrDefault(i => i.Kind == CartLineKind.EventTicket && i.EventId == eventId && i.Origin?.CardUuid == origin.CardUuid);
        var inCart = existing?.Quantity ?? 0;
        if (inCart >= allowed) return 0;

        if (existing is not null)
        {
            existing.Quantity = inCart + 1;
            existing.Refresh(eventName, categoryName, categoryName, unitPrice);
            existing.RefreshOrigin(origin with { Cap = allowed });
            return 1;
        }
        _items.Add(new CartLine(CartLineKind.EventTicket, eventId, seasonId, eventName, tierId, categoryName, categoryName,
            unitPrice, 1, [], origin with { Cap = allowed }));
        return 1;
    }

    public void AddOrderAddOns(IEnumerable<CartAddOn> addOns)
    {
        foreach (var addOn in addOns)
            if (_orderAddOns.All(a => a.Id != addOn.Id))
                _orderAddOns.Add(addOn);
    }

    public void RemoveOrderAddOn(int addOnId) => _orderAddOns.RemoveAll(a => a.Id == addOnId);

    public void SetQuantity(string key, int quantity)
    {
        var line = _items.FirstOrDefault(i => i.Key == key);
        if (line is null) return;
        if (line.IsConversion) quantity = Math.Min(quantity, line.OriginCap > 0 ? line.OriginCap : 1);
        if (quantity <= 0) _items.Remove(line);
        else line.Quantity = Math.Min(quantity, MaxQuantityPerLine);
        PruneOrphanedOrderAddOns();
    }

    public void Remove(string key)
    {
        _items.RemoveAll(i => i.Key == key);
        PruneOrphanedOrderAddOns();
    }

    public void Clear()
    {
        _items.Clear();
        _orderAddOns.Clear();
    }

    private void PruneOrphanedOrderAddOns()
    {
        if (_orderAddOns.Count == 0) return;
        var seasonsWithPass = _items.Where(i => i.Kind == CartLineKind.SeasonPass).Select(i => i.SeasonId).ToHashSet();
        _orderAddOns.RemoveAll(a => !seasonsWithPass.Contains(a.SeasonId));
    }

    private int TicketsFor(int eventId) => Allocations()
        .Where(a => a.EventId == eventId)
        .Sum(a => a.Quantity);

    private int ConversionsFor(int eventId, Guid cardUuid) => _items
        .Where(i => i.Kind == CartLineKind.EventTicket && i.EventId == eventId && i.Origin?.CardUuid == cardUuid)
        .Sum(i => i.Quantity);

    private static void RequirePositive(int quantity)
    {
        if (quantity < 1) throw new DomainException("Menge muss mindestens 1 sein.");
    }
}
