using RedAnts.Ticketing.Domain;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;
using A = RedAnts.Ticketing.Infrastructure.Content.TicketingAliases;

namespace RedAnts.Ticketing.Infrastructure.Content;

public sealed class TicketingContentDefaultsComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationHandler<ContentSavedNotification, TicketingContentDefaults>();
}

public sealed class TicketingContentDefaults(
    IContentService contentService,
    IPublishedUrlProvider urlProvider,
    IUmbracoContextFactory umbracoContextFactory)
    : INotificationHandler<ContentSavedNotification>
{
    public void Handle(ContentSavedNotification notification)
    {
        var nodes = notification.SavedEntities
            .Where(e => e.ContentType.Alias is A.EventType or A.SeasonType).ToList();
        if (nodes.Count == 0) return;

        using var _ = umbracoContextFactory.EnsureUmbracoContext();
        foreach (var entity in nodes)
        {
            var changed = TicketingLinks.TryApply(entity, urlProvider);
            changed |= EventOpponentDefault.TryApply(entity);
            if (changed) contentService.Save(entity);
        }
    }
}

internal static class EventOpponentDefault
{
    public static bool TryApply(IContent node)
    {
        if (node.ContentType.Alias != A.EventType) return false;
        if (!string.IsNullOrWhiteSpace(node.GetValue<string>(A.EventOpponent))) return false;

        var opponent = Event.OpponentFromName(node.Name);
        if (string.IsNullOrWhiteSpace(opponent)) return false;

        node.SetValue(A.EventOpponent, opponent);
        return true;
    }
}

internal static class TicketingLinks
{
    public static bool TryApply(IContent node, IPublishedUrlProvider urlProvider)
    {
        var url = urlProvider.GetUrl(node.Id, UrlMode.Relative);
        if (string.IsNullOrEmpty(url) || url == "#") return false;

        var secret = node.Key.ToString().Split('-')[0];
        var publicLink = url;
        var internLink = url.TrimEnd('/') + "?secret=" + secret;

        if (node.GetValue<string>(A.PublicLink) == publicLink && node.GetValue<string>(A.InternLink) == internLink)
            return false;

        node.SetValue(A.PublicLink, publicLink);
        node.SetValue(A.InternLink, internLink);
        return true;
    }
}
