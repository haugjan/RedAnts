// Uses Umbraco 17 APIs deprecated for removal in Umbraco 18 (content/data-type Save, DataType GetAll,
// FileService templates, Constants.Security.SuperUserId, IPublishedContent.Parent, SpecialDbTypes.NTEXT).
// Still functional; migrate to the async management services at the Umbraco 18 upgrade.
#pragma warning disable CS0618
using RedAnts.Ticketing.Domain;
using RedAnts.Ticketing.Features.Catalog.Shop;
using RedAnts.Ticketing.Infrastructure;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using A = RedAnts.Ticketing.Infrastructure.Content.TicketingAliases;

namespace RedAnts.Ticketing.Features.Catalog.Infrastructure;

internal static class CatalogContentMapper
{
    public static string SecretFromKey(Guid key) => key.ToString().Split('-')[0];

    public static Season ToSeason(IPublishedContent node) =>
        Season.FromPersistence(
            node.Id,
            node.Name,
            DateOnly.FromDateTime(node.Value<DateTime>(A.SeasonStartDate)),
            DateOnly.FromDateTime(node.Value<DateTime>(A.SeasonEndDate)),
            TicketingMappers.ParseEnum(node.Value<string>(A.SeasonStatus) ?? "", SeasonStatus.Draft),
            MediaUrl(node, A.SeasonImage),
            SecretFromKey(node.Key));

    public static Venue ToVenue(IPublishedContent node) =>
        Venue.FromPersistence(
            node.Id,
            node.Name,
            node.Value<string>(A.VenueGoogleGeoId),
            MediaUrl(node, A.VenueImage),
            node.Value<string>(A.VenueDescription),
            node.Value<string>(A.VenueAddress));

    private static string? MediaUrl(IPublishedContent node, string alias) =>
        node.Value<IPublishedContent>(alias)?.Url();

    public static ExternalEvent ToExternalEvent(IPublishedContent node)
    {
        var start = node.Value<DateTime>(A.EventStart);

        return new ExternalEvent(
            node.Id,
            node.Name,
            node.Parent?.Id ?? 0,
            DateOnly.FromDateTime(start),
            TimeOnly.FromDateTime(start),
            node.Value<bool>(A.EventTimeUnknown),
            node.Value<string>(A.ExternalEventLocation),
            MediaUrl(node, A.EventHomeTeamLogo),
            MediaUrl(node, A.EventAwayTeamLogo));
    }

    public static Event ToEvent(IPublishedContent node)
    {
        var start = node.Value<DateTime>(A.EventStart);
        var venue = node.Value<IPublishedContent>(A.EventVenue);

        return Event.FromPersistence(
            node.Id,
            node.Name,
            node.Value<string>(A.EventText),
            node.Parent?.Id ?? 0,
            DateOnly.FromDateTime(start),
            TimeOnly.FromDateTime(start),
            node.Value<bool>(A.EventTimeUnknown),
            venue?.Id ?? 0,
            TicketingMappers.ParseEnum(node.Value<string>(A.EventStatus) ?? "", EventStatus.Draft),
            MediaUrl(node, A.EventImage),
            MediaUrl(node, A.EventHomeTeamLogo),
            MediaUrl(node, A.EventAwayTeamLogo),
            SecretFromKey(node.Key),
            node.Value<string>(A.EventOpponent),
            node.Value<string>(A.EventCompetition));
    }
}

internal sealed class CatalogContentSource(IPublishedContentQuery query, IUmbracoContextFactory contextFactory)
{
    public T Read<T>(Func<T> read)
    {
        using var _ = contextFactory.EnsureUmbracoContext();
        return read();
    }

    public IPublishedContent? Root() =>
        query.ContentAtRoot().FirstOrDefault(c => c.ContentType.Alias == A.RootType);

    public IPublishedContent? ById(int id) => query.Content(id);

    private IPublishedContent? Folder(string alias) =>
        (Root()?.Children() ?? []).FirstOrDefault(c => c.ContentType.Alias == alias);

    public IEnumerable<IPublishedContent> Seasons() =>
        (Folder(A.SeasonsFolderType)?.Children() ?? []).Where(c => c.ContentType.Alias == A.SeasonType);

    public IEnumerable<IPublishedContent> Venues() =>
        (Folder(A.VenuesFolderType)?.Children() ?? []).Where(c => c.ContentType.Alias == A.VenueType);

    public IEnumerable<IPublishedContent> Events() =>
        Seasons().SelectMany(s => (s.Children() ?? []).Where(c => c.ContentType.Alias == A.EventType));

    public IEnumerable<IPublishedContent> ExternalEvents() =>
        Seasons().SelectMany(s => (s.Children() ?? []).Where(c => c.ContentType.Alias == A.ExternalEventType));
}

public sealed class UmbracoSeasons(IPublishedContentQuery query, IUmbracoContextFactory contextFactory) : ISeasonReader
{
    private readonly CatalogContentSource _src = new(query, contextFactory);

    public Task<IReadOnlyList<Season>> GetAllAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Season>>(
            () => _src.Seasons().Select(CatalogContentMapper.ToSeason).ToList()));

    public Task<IReadOnlyList<Season>> GetPublicOpenAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Season>>(
            () => _src.Seasons().Select(CatalogContentMapper.ToSeason)
                .Where(s => s.Status == SeasonStatus.Open).ToList()));

    public Task<Season?> FindByIdAsync(int id) =>
        Task.FromResult(_src.Read(() =>
        {
            var node = _src.ById(id);
            return node?.ContentType.Alias == A.SeasonType ? CatalogContentMapper.ToSeason(node) : null;
        }));
}

public sealed class UmbracoVenues(IPublishedContentQuery query, IUmbracoContextFactory contextFactory) : IVenueReader
{
    private readonly CatalogContentSource _src = new(query, contextFactory);

    public Task<IReadOnlyList<Venue>> GetAllAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Venue>>(
            () => _src.Venues().Select(CatalogContentMapper.ToVenue).ToList()));

    public Task<Venue?> FindByIdAsync(int id) =>
        Task.FromResult(_src.Read(() =>
        {
            var node = _src.ById(id);
            return node?.ContentType.Alias == A.VenueType ? CatalogContentMapper.ToVenue(node) : null;
        }));
}

public sealed class UmbracoEvents(IPublishedContentQuery query, IUmbracoContextFactory contextFactory) : IEventReader
{
    private readonly CatalogContentSource _src = new(query, contextFactory);

    public Task<IReadOnlyList<Event>> GetAllAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Event>>(
            () => _src.Events().Select(CatalogContentMapper.ToEvent).ToList()));

    public Task<IReadOnlyList<Event>> GetPublicOpenAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Event>>(() =>
        {
            var today = SwissTime.Today;
            return _src.Events().Select(CatalogContentMapper.ToEvent)
                .Where(e => e.Status == EventStatus.Open && e.Date >= today)
                .OrderBy(e => e.Date).ThenBy(e => e.StartTime)
                .ToList();
        }));

    public Task<IReadOnlyList<Event>> GetUpcomingForScanningAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<Event>>(() =>
        {
            var today = SwissTime.Today;
            return _src.Events().Select(CatalogContentMapper.ToEvent)
                .Where(e => e.Date >= today)
                .OrderBy(e => e.Date).ThenBy(e => e.StartTime)
                .ToList();
        }));

    public Task<IReadOnlyList<Event>> GetBySeasonAsync(int seasonId) =>
        Task.FromResult(_src.Read<IReadOnlyList<Event>>(() =>
        {
            var season = _src.ById(seasonId);
            return (season?.Children() ?? []).Where(c => c.ContentType.Alias == A.EventType)
                .Select(CatalogContentMapper.ToEvent)
                .OrderBy(e => e.Date).ThenBy(e => e.StartTime)
                .ToList();
        }));

    public Task<Event?> FindByIdAsync(int id) =>
        Task.FromResult(_src.Read(() =>
        {
            var node = _src.ById(id);
            return node?.ContentType.Alias == A.EventType ? CatalogContentMapper.ToEvent(node) : null;
        }));
}

public sealed class UmbracoExternalEvents(IPublishedContentQuery query, IUmbracoContextFactory contextFactory) : IExternalEventReader
{
    private readonly CatalogContentSource _src = new(query, contextFactory);

    public Task<IReadOnlyList<ExternalEvent>> GetUpcomingAsync() =>
        Task.FromResult(_src.Read<IReadOnlyList<ExternalEvent>>(() =>
        {
            var today = SwissTime.Today;
            return _src.ExternalEvents().Select(CatalogContentMapper.ToExternalEvent)
                .Where(e => e.Date >= today)
                .OrderBy(e => e.Date).ThenBy(e => e.StartTime)
                .ToList();
        }));
}
