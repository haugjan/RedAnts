// Uses Umbraco 17 APIs deprecated for removal in Umbraco 18 (content/data-type Save, DataType GetAll,
// FileService templates, Constants.Security.SuperUserId, IPublishedContent.Parent, SpecialDbTypes.NTEXT).
// Still functional; migrate to the async management services at the Umbraco 18 upgrade.
#pragma warning disable CS0618
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;
using A = RedAnts.Ticketing.Infrastructure.Content.TicketingAliases;

namespace RedAnts.Ticketing.Infrastructure.Content;

public sealed class TicketingContentTypeSeederComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, TicketingContentTypeSeeder>();
}

public sealed class TicketingContentTypeSeeder(
    IContentTypeService contentTypeService,
    IContentService contentService,
    IDataTypeService dataTypeService,
    IFileService fileService,
    IWebHostEnvironment hostEnvironment,
    IShortStringHelper shortStringHelper,
    PropertyEditorCollection propertyEditors,
    IConfigurationEditorJsonSerializer serializer,
    IPublishedUrlProvider urlProvider,
    IUmbracoContextFactory umbracoContextFactory,
    IKeyValueService keyValueService,
    ILogger<TicketingContentTypeSeeder> logger) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const int SuperUser = Constants.Security.SuperUserId;
    private const string OpponentLabel = "Gegner";
    private const string OpponentHint = "Steht so auf dem gedruckten Ticket. Leer lassen übernimmt den Teil des Anlassnamens nach «vs.».";
    private const string CompetitionLabel = "Wettbewerb";
    private const string CompetitionHint = "Zusatz neben HEIMSPIEL auf dem gedruckten Ticket, etwa «CUP 1/2 Final». Leer lassen zeigt nur HEIMSPIEL.";
    private const string Group = "content";
    private const string GroupName = "Inhalt";

    public Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            EnsureContentTypes();
            EnsurePublicPageTypes();
            EnsureExternalEventType();
            EnsureAddedProperties();
            EnsureVenueAddressProperty();
            EnsureContentStructure();
            EnsureMailSettings();
            ConsolidateSaisonsNode();
            EnsureVenuePicker();
            RefreshAccessLinks();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "TicketingContentTypeSeeder failed.");
        }
        return Task.CompletedTask;
    }

    private const string AccessLinksStateKey = "RedAnts.Ticketing.AccessLinksInitialized";

    private void RefreshAccessLinks()
    {
        if (!string.IsNullOrEmpty(keyValueService.GetValue(AccessLinksStateKey))) return;

        using var ctxRef = umbracoContextFactory.EnsureUmbracoContext();
        foreach (var typeAlias in new[] { A.EventType, A.SeasonType })
        {
            var ct = contentTypeService.Get(typeAlias);
            if (ct is null) continue;

            foreach (var item in contentService.GetPagedOfType(ct.Id, 0, 1000, out _, null!))
            {
                if (!TicketingLinks.TryApply(item, urlProvider)) continue;
                contentService.Save(item, SuperUser);
                logger.LogInformation("TicketingContentTypeSeeder: refreshed access links for '{Name}' -> {Link}",
                    item.Name, item.GetValue<string>(A.PublicLink));
            }
        }

        keyValueService.SetValue(AccessLinksStateKey, "1");
    }

    private void EnsureContentTypes()
    {
        if (contentTypeService.Get(A.RootType) is not null) return;

        var all = dataTypeService.GetAll().ToList();
        IDataType ByEditor(string alias) => all.First(d => d.EditorAlias == alias);

        var textBox = ByEditor("Umbraco.TextBox");
        var textArea = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.TextArea") ?? textBox;
        var richText = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.RichText") ?? textBox;
        var mediaPicker = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.MediaPicker3") ?? textBox;
        var contentPicker = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.ContentPicker") ?? textBox;
        var labelType = EnsureLabel(all);
        var statusDropdown = EnsureStatusDropdown(all);
        var boolean = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.TrueFalse") ?? EnsureToggle(all);
        var dateCh = EnsureDatePicker(all, "Ticketing Datum (CH)", "DD.MM.YYYY");
        var dateTimeCh = EnsureDatePicker(all, "Ticketing Datum + Zeit (CH)", "DD.MM.YYYY HH:mm");

        var venueTpl = EnsureTemplate("TicketVenue");
        var eventTpl = EnsureTemplate("TicketEvent");
        var seasonTpl = EnsureTemplate("TicketSeason");

        var venue = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.VenueType, Name = "Ort", Icon = "icon-map-location"
        };
        venue.AddPropertyType(Prop(textArea, A.VenueAddress, "Adresse"), Group, GroupName);
        venue.AddPropertyType(Prop(textBox, A.VenueGoogleGeoId, "Google Geo ID"), Group, GroupName);
        venue.AddPropertyType(Prop(mediaPicker, A.VenueImage, "Bild"), Group, GroupName);
        venue.AddPropertyType(Prop(richText, A.VenueDescription, "Beschreibung"), Group, GroupName);
        venue.AddPropertyType(Prop(richText, A.VenueArrival, "Anreise"), Group, GroupName);
        AssignTemplate(venue, venueTpl);
        contentTypeService.Save(venue, SuperUser);

        var evt = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.EventType, Name = "Anlass", Icon = "icon-calendar"
        };
        evt.AddPropertyType(Prop(richText, A.EventText, "Text"), Group, GroupName);
        evt.AddPropertyType(PropWithHint(textBox, A.EventOpponent, OpponentLabel, OpponentHint), Group, GroupName);
        evt.AddPropertyType(PropWithHint(textBox, A.EventCompetition, CompetitionLabel, CompetitionHint), Group, GroupName);
        evt.AddPropertyType(Prop(dateTimeCh, A.EventStart, "Beginn"), Group, GroupName);
        evt.AddPropertyType(PropWithHint(boolean, A.EventTimeUnknown, "Zeit noch unbekannt", "Wenn aktiviert, wird überall nur das Datum angezeigt."), Group, GroupName);
        evt.AddPropertyType(Prop(contentPicker, A.EventVenue, "Ort"), Group, GroupName);
        evt.AddPropertyType(Prop(statusDropdown, A.EventStatus, "Status"), Group, GroupName);
        evt.AddPropertyType(Prop(mediaPicker, A.EventImage, "Eventbild"), "media", "Bilder");
        evt.AddPropertyType(Prop(mediaPicker, A.EventHomeTeamLogo, "Logo Heimteam"), "media", "Bilder");
        evt.AddPropertyType(Prop(mediaPicker, A.EventAwayTeamLogo, "Logo Auswärtsteam"), "media", "Bilder");
        evt.AddPropertyType(PropWithHint(labelType, A.PublicLink, "Öffentlicher Link", "Automatisch generiert (ohne Geheimnis)."), "access", "Zugriff");
        evt.AddPropertyType(PropWithHint(labelType, A.InternLink, "Interner Link (mit Geheimnis)", "Automatisch generiert; nur mit diesem Link aufrufbar."), "access", "Zugriff");
        AssignTemplate(evt, eventTpl);
        contentTypeService.Save(evt, SuperUser);

        var season = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.SeasonType, Name = "Saison", Icon = "icon-time"
        };
        season.AddPropertyType(Prop(dateCh, A.SeasonStartDate, "Start"), Group, GroupName);
        season.AddPropertyType(Prop(dateCh, A.SeasonEndDate, "Ende"), Group, GroupName);
        season.AddPropertyType(Prop(statusDropdown, A.SeasonStatus, "Status"), Group, GroupName);
        season.AddPropertyType(Prop(mediaPicker, A.SeasonImage, "Bild"), Group, GroupName);
        season.AddPropertyType(PropWithHint(labelType, A.PublicLink, "Öffentlicher Link", "Automatisch generiert (ohne Geheimnis)."), "access", "Zugriff");
        season.AddPropertyType(PropWithHint(labelType, A.InternLink, "Interner Link (mit Geheimnis)", "Automatisch generiert; nur mit diesem Link aufrufbar."), "access", "Zugriff");
        season.AllowedContentTypes = new[] { new ContentTypeSort(evt.Key, 0, evt.Alias) };
        AssignTemplate(season, seasonTpl);
        contentTypeService.Save(season, SuperUser);

        var seasonsFolder = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.SeasonsFolderType, Name = "Saisons", Icon = "icon-folder"
        };
        seasonsFolder.AllowedContentTypes = new[] { new ContentTypeSort(season.Key, 0, season.Alias) };
        contentTypeService.Save(seasonsFolder, SuperUser);

        var venuesFolder = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.VenuesFolderType, Name = "Orte", Icon = "icon-folder"
        };
        venuesFolder.AllowedContentTypes = new[] { new ContentTypeSort(venue.Key, 0, venue.Alias) };
        contentTypeService.Save(venuesFolder, SuperUser);

        var root = new ContentType(shortStringHelper, Constants.System.Root)
        {
            Alias = A.RootType, Name = "Ticketing", Icon = "icon-tickets", AllowedAsRoot = true
        };
        root.AllowedContentTypes = new[]
        {
            new ContentTypeSort(seasonsFolder.Key, 0, seasonsFolder.Alias),
            new ContentTypeSort(venuesFolder.Key, 1, venuesFolder.Alias)
        };
        contentTypeService.Save(root, SuperUser);

        logger.LogInformation("TicketingContentTypeSeeder: created document types.");
    }

    private void EnsureContentStructure()
    {
        if (contentService.GetRootContent().Any(c => c.ContentType.Alias == A.RootType)) return;

        var root = contentService.Create("Ticketing", Constants.System.Root, A.RootType);
        Publish(root);

        var seasonsFolder = contentService.Create("Seasons", root.Id, A.SeasonsFolderType);
        Publish(seasonsFolder);

        var venuesFolder = contentService.Create("Orte", root.Id, A.VenuesFolderType);
        Publish(venuesFolder);

        logger.LogInformation("TicketingContentTypeSeeder: created content structure (root + folders).");
    }

    private void EnsurePublicPageTypes()
    {
        var all = dataTypeService.GetAll().ToList();
        var textBox = all.First(d => d.EditorAlias == "Umbraco.TextBox");
        var richText = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.RichText") ?? textBox;
        var mediaPicker = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.MediaPicker3") ?? textBox;

        var root = contentTypeService.Get(A.RootType);
        if (root is not null)
        {
            var rootChanged = false;
            if (!root.PropertyTypeExists(A.HeaderText))
            {
                root.AddPropertyType(Prop(textBox, A.HeaderText, "Headertext"), Group, GroupName);
                rootChanged = true;
            }
            if (!root.PropertyTypeExists(A.HeaderImage))
            {
                root.AddPropertyType(Prop(mediaPicker, A.HeaderImage, "Headerbild"), Group, GroupName);
                rootChanged = true;
            }
            if (root.DefaultTemplate is null)
            {
                AssignTemplate(root, EnsureTemplate("TicketingHome"));
                rootChanged = true;
            }
            if (rootChanged) contentTypeService.Save(root, SuperUser);
        }

        var seasonsFolder = contentTypeService.Get(A.SeasonsFolderType);
        if (seasonsFolder is not null)
        {
            var folderChanged = false;
            if (!seasonsFolder.PropertyTypeExists(A.HeaderText))
            {
                seasonsFolder.AddPropertyType(Prop(textBox, A.HeaderText, "Header"), Group, GroupName);
                folderChanged = true;
            }
            if (!seasonsFolder.PropertyTypeExists(A.HeaderImage))
            {
                seasonsFolder.AddPropertyType(Prop(mediaPicker, A.HeaderImage, "Headerbild"), Group, GroupName);
                folderChanged = true;
            }
            if (!seasonsFolder.PropertyTypeExists(A.PromoBodyText))
            {
                seasonsFolder.AddPropertyType(Prop(richText, A.PromoBodyText, "Text"), Group, GroupName);
                folderChanged = true;
            }
            var promoTemplate = EnsureTemplate("SaisonsPromo");
            if (promoTemplate is not null && seasonsFolder.DefaultTemplate is null)
            {
                AssignTemplate(seasonsFolder, promoTemplate);
                folderChanged = true;
            }
            if (folderChanged) contentTypeService.Save(seasonsFolder, SuperUser);
        }
    }

    private void EnsureExternalEventType()
    {
        var all = dataTypeService.GetAll().ToList();
        var textBox = all.First(d => d.EditorAlias == "Umbraco.TextBox");
        var mediaPicker = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.MediaPicker3") ?? textBox;
        var boolean = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.TrueFalse") ?? EnsureToggle(all);
        var dateTimeCh = EnsureDatePicker(all, "Ticketing Datum + Zeit (CH)", "DD.MM.YYYY HH:mm");

        var external = contentTypeService.Get(A.ExternalEventType);
        if (external is null)
        {
            external = new ContentType(shortStringHelper, Constants.System.Root)
            {
                Alias = A.ExternalEventType, Name = "Externer Anlass", Icon = "icon-globe"
            };
            external.AddPropertyType(Prop(dateTimeCh, A.EventStart, "Beginn"), Group, GroupName);
            external.AddPropertyType(PropWithHint(boolean, A.EventTimeUnknown, "Zeit noch unbekannt",
                "Wenn aktiviert, wird überall nur das Datum angezeigt."), Group, GroupName);
            external.AddPropertyType(PropWithHint(textBox, A.ExternalEventLocation, "Ort",
                "Freier Text, zum Beispiel 'Stighag, Kloten'."), Group, GroupName);
            external.AddPropertyType(PropWithHint(mediaPicker, A.EventHomeTeamLogo, "Logo Heimteam",
                "Das gastgebende Team."), "media", "Bilder");
            external.AddPropertyType(PropWithHint(mediaPicker, A.EventAwayTeamLogo, "Logo Auswärtsteam",
                "In der Regel die Red Ants."), "media", "Bilder");
            contentTypeService.Save(external, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: created the external-event document type.");
        }

        var season = contentTypeService.Get(A.SeasonType);
        if (season is null) return;

        var allowed = season.AllowedContentTypes?.ToList() ?? new List<ContentTypeSort>();
        if (allowed.Any(s => s.Alias == A.ExternalEventType)) return;

        allowed.Add(new ContentTypeSort(external.Key, allowed.Count, external.Alias));
        season.AllowedContentTypes = allowed;
        contentTypeService.Save(season, SuperUser);
        logger.LogInformation("TicketingContentTypeSeeder: allowed external events below a season.");
    }

    private void EnsureAddedProperties()
    {
        EnsureProperty(A.EventType, "Umbraco.TrueFalse", A.EventTimeUnknown, "Zeit noch unbekannt", "Wenn aktiviert, wird überall nur das Datum angezeigt.");
        EnsureProperty(A.EventType, "Umbraco.TextBox", A.EventOpponent, OpponentLabel, OpponentHint);
        EnsureProperty(A.EventType, "Umbraco.TextBox", A.EventCompetition, CompetitionLabel, CompetitionHint);
        EnsureProperty(A.VenueType, "Umbraco.RichText", A.VenueArrival, "Anreise");
    }

    private void EnsureProperty(string typeAlias, string editorAlias, string propertyAlias, string name, string? hint = null)
    {
        var type = contentTypeService.Get(typeAlias);
        if (type is null || type.PropertyTypeExists(propertyAlias)) return;

        var all = dataTypeService.GetAll().ToList();
        var dataType = all.FirstOrDefault(d => d.EditorAlias == editorAlias)
            ?? (editorAlias == "Umbraco.TrueFalse" ? EnsureToggle(all) : all.First(d => d.EditorAlias == "Umbraco.TextBox"));
        type.AddPropertyType(hint is null ? Prop(dataType, propertyAlias, name) : PropWithHint(dataType, propertyAlias, name, hint), Group, GroupName);
        contentTypeService.Save(type, SuperUser);
        logger.LogInformation("TicketingContentTypeSeeder: added '{Alias}' to '{Type}'.", propertyAlias, typeAlias);
    }


    private void EnsureVenueAddressProperty()
    {
        var venue = contentTypeService.Get(A.VenueType);
        if (venue is null) return;

        var textArea = dataTypeService.GetAll().FirstOrDefault(d => d.EditorAlias == "Umbraco.TextArea");
        if (textArea is null) return;

        var existing = venue.PropertyTypes.FirstOrDefault(p => p.Alias == A.VenueAddress);
        if (existing is null)
        {
            venue.AddPropertyType(Prop(textArea, A.VenueAddress, "Adresse"), Group, GroupName);
            contentTypeService.Save(venue, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: added '{Alias}' to the venue type.", A.VenueAddress);
        }
        else if (existing.DataTypeKey != textArea.Key)
        {
            existing.DataTypeId = textArea.Id;
            existing.DataTypeKey = textArea.Key;
            contentTypeService.Save(venue, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: switched '{Alias}' to a multi-line field.", A.VenueAddress);
        }
    }

    private void EnsureMailSettings()
    {
        var all = dataTypeService.GetAll().ToList();
        var textBox = all.First(d => d.EditorAlias == "Umbraco.TextBox");
        var textArea = all.FirstOrDefault(d => d.EditorAlias == "Umbraco.TextArea") ?? textBox;

        var settingsType = contentTypeService.Get(A.MailTextsType);
        if (settingsType is null)
        {
            settingsType = new ContentType(shortStringHelper, Constants.System.Root)
            {
                Alias = A.MailTextsType, Name = "E-Mail-Texte", Icon = "icon-message"
            };
            EnsureMailProperties(settingsType, textBox, textArea);
            contentTypeService.Save(settingsType, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: created the mail-texts document type.");
        }
        else if (EnsureMailProperties(settingsType, textBox, textArea))
        {
            contentTypeService.Save(settingsType, SuperUser);
        }

        var root = contentTypeService.Get(A.RootType);
        if (root is not null)
        {
            var allowed = root.AllowedContentTypes?.ToList() ?? new List<ContentTypeSort>();
            if (allowed.All(s => s.Alias != A.MailTextsType))
            {
                allowed.Add(new ContentTypeSort(settingsType.Key, allowed.Count, settingsType.Alias));
                root.AllowedContentTypes = allowed;
                contentTypeService.Save(root, SuperUser);
            }
        }

        var rootNode = contentService.GetRootContent().FirstOrDefault(c => c.ContentType.Alias == A.RootType);
        if (rootNode is null) return;

        var node = contentService.GetPagedChildren(rootNode.Id, 0, 100, out _)
            .FirstOrDefault(c => c.ContentType.Alias == A.MailTextsType);
        if (node is null)
        {
            node = contentService.Create("E-Mail-Texte", rootNode.Id, A.MailTextsType);
            Publish(node);
            logger.LogInformation("TicketingContentTypeSeeder: created the mail-texts settings node.");
        }
    }

    private bool EnsureMailProperties(IContentType type, IDataType textBox, IDataType textArea)
    {
        var changed = false;
        changed |= AddMailProp(type, textBox, A.HelperInviteMailSubject, "Helfereinladung (Betreff)", null);
        changed |= AddMailProp(type, textArea, A.HelperInviteMailBody, "Helfereinladung (Text)",
            "Platzhalter: {Vorname}, {Nachname}, {Passwort}, {Link}");
        const string memberHint = "Platzhalter: {Vorname}, {Nachname}, {Name}, {Saison}, {Anzahl}";
        changed |= AddMailProp(type, textBox, A.MemberCardMailSubject, "Mitgliederkarte Red Ants (Betreff)", memberHint);
        changed |= AddMailProp(type, textArea, A.MemberCardMailBody, "Mitgliederkarte Red Ants (Text)", memberHint);
        changed |= AddMailProp(type, textBox, A.MemberCardBlock4PrivateMailSubject, "Mitgliederkarte Block 4 Privat (Betreff)", memberHint);
        changed |= AddMailProp(type, textArea, A.MemberCardBlock4PrivateMailBody, "Mitgliederkarte Block 4 Privat (Text)", memberHint);
        changed |= AddMailProp(type, textBox, A.MemberCardBlock4CompanyMailSubject, "Mitgliederkarte Block 4 Firma (Betreff)", memberHint);
        changed |= AddMailProp(type, textArea, A.MemberCardBlock4CompanyMailBody, "Mitgliederkarte Block 4 Firma (Text)", memberHint);
        changed |= Relabel(type, A.MemberCardMailSubject, "Mitgliederkarte Red Ants (Betreff)");
        changed |= Relabel(type, A.MemberCardMailBody, "Mitgliederkarte Red Ants (Text)");
        foreach (var alias in new[]
                 {
                     A.MemberCardMailSubject, A.MemberCardMailBody,
                     A.MemberCardBlock4PrivateMailSubject, A.MemberCardBlock4PrivateMailBody,
                     A.MemberCardBlock4CompanyMailSubject, A.MemberCardBlock4CompanyMailBody
                 })
            changed |= Redescribe(type, alias, memberHint);
        changed |= AddMailProp(type, textBox, A.SeasonPassMailSubject, "Saisonkarte (Betreff)", null);
        changed |= AddMailProp(type, textArea, A.SeasonPassMailBody, "Saisonkarte (Text)",
            "Platzhalter: {Vorname}, {Nachname}, {Name}, {Saison}");
        changed |= AddMailProp(type, textBox, A.EventTicketMailSubject, "Spielticket (Betreff)", null);
        changed |= AddMailProp(type, textArea, A.EventTicketMailBody, "Spielticket (Text)",
            "Platzhalter: {Name}, {Anlass}, {Datum}");
        changed |= AddMailProp(type, textBox, A.FlexTicketMailSubject, "Flexticket (Betreff)", null);
        changed |= AddMailProp(type, textArea, A.FlexTicketMailBody, "Flexticket (Text)",
            "Platzhalter: {Name}, {Saison}");
        return changed;
    }

    private static bool Relabel(IContentType type, string alias, string name)
    {
        var prop = type.PropertyTypes.FirstOrDefault(p => p.Alias == alias);
        if (prop is null || prop.Name == name) return false;
        prop.Name = name;
        return true;
    }

    private static bool Redescribe(IContentType type, string alias, string description)
    {
        var prop = type.PropertyTypes.FirstOrDefault(p => p.Alias == alias);
        if (prop is null || prop.Description == description) return false;
        prop.Description = description;
        return true;
    }

    private bool AddMailProp(IContentType type, IDataType dataType, string alias, string name, string? hint)
    {
        if (type.PropertyTypeExists(alias)) return false;
        var prop = hint is null ? Prop(dataType, alias, name) : PropWithHint(dataType, alias, name, hint);
        type.AddPropertyType(prop, Group, GroupName);
        return true;
    }

    private const string ObsoleteSaisonsPromoType = "saisonsPromo";

    private void ConsolidateSaisonsNode()
    {
        EnsureNodeTemplate(A.RootType, "TicketingHome");

        var seasonsFolder = FindSeasonsFolderNode();
        if (seasonsFolder is not null)
        {
            var promoTemplate = fileService.GetTemplate("SaisonsPromo");
            var folderChanged = false;

            var promoNode = contentService.GetRootContent()
                .FirstOrDefault(c => c.ContentType.Alias == ObsoleteSaisonsPromoType);
            if (promoNode is not null)
            {
                folderChanged |= CopyIfEmpty(promoNode, seasonsFolder, A.HeaderText);
                folderChanged |= CopyIfEmpty(promoNode, seasonsFolder, A.HeaderImage);
                folderChanged |= CopyIfEmpty(promoNode, seasonsFolder, A.PromoBodyText);
            }

            if (string.IsNullOrWhiteSpace(seasonsFolder.GetValue<string>(A.HeaderText)))
            {
                seasonsFolder.SetValue(A.HeaderText, "Saisonkarten");
                folderChanged = true;
            }
            if (promoTemplate is not null && seasonsFolder.TemplateId != promoTemplate.Id)
            {
                seasonsFolder.TemplateId = promoTemplate.Id;
                folderChanged = true;
            }
            if (seasonsFolder.Name != "Seasons")
            {
                seasonsFolder.Name = "Seasons";
                folderChanged = true;
            }
            if (folderChanged) Publish(seasonsFolder);

            if (promoNode is not null)
            {
                contentService.Delete(promoNode, SuperUser);
                logger.LogInformation("TicketingContentTypeSeeder: removed redundant Saisons promo root node.");
            }
        }

        var obsoleteType = contentTypeService.Get(ObsoleteSaisonsPromoType);
        if (obsoleteType is not null
            && !contentService.GetRootContent().Any(c => c.ContentType.Alias == ObsoleteSaisonsPromoType))
        {
            contentTypeService.Delete(obsoleteType, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: removed obsolete saisonsPromo document type.");
        }
    }

    private IContent? FindSeasonsFolderNode() => FindFolderNode(A.SeasonsFolderType);

    private IContent? FindFolderNode(string folderTypeAlias)
    {
        var root = contentService.GetRootContent().FirstOrDefault(c => c.ContentType.Alias == A.RootType);
        if (root is null) return null;
        return contentService.GetPagedChildren(root.Id, 0, 100, out _)
            .FirstOrDefault(c => c.ContentType.Alias == folderTypeAlias);
    }

    private void EnsureVenuePicker()
    {
        var venuesFolder = FindFolderNode(A.VenuesFolderType);
        if (venuesFolder is null) return;

        var startNode = venuesFolder.Key.ToString();

        const string name = "Ticketing Ort (Venues)";
        var picker = dataTypeService.GetAll().FirstOrDefault(d => d.Name == name);
        if (picker is null)
        {
            if (!propertyEditors.TryGet("Umbraco.ContentPicker", out var editor)) return;
            picker = new DataType(editor, serializer)
            {
                Name = name,
                EditorUiAlias = "Umb.PropertyEditorUi.DocumentPicker",
                DatabaseType = ValueStorageType.Nvarchar,
                ConfigurationData = new Dictionary<string, object> { ["startNodeId"] = startNode }
            };
            dataTypeService.Save(picker);
        }
        else
        {
            var current = picker.ConfigurationData.TryGetValue("startNodeId", out var v) ? v as string : null;
            if (current != startNode)
            {
                picker.ConfigurationData = new Dictionary<string, object> { ["startNodeId"] = startNode };
                dataTypeService.Save(picker);
            }
        }

        var evt = contentTypeService.Get(A.EventType);
        var venueProp = evt?.PropertyTypes.FirstOrDefault(p => p.Alias == A.EventVenue);
        if (evt is not null && venueProp is not null && venueProp.DataTypeKey != picker.Key)
        {
            venueProp.DataTypeId = picker.Id;
            venueProp.DataTypeKey = picker.Key;
            contentTypeService.Save(evt, SuperUser);
            logger.LogInformation("TicketingContentTypeSeeder: restricted the event venue picker to the Orte folder.");
        }
    }

    private static bool CopyIfEmpty(IContent from, IContent to, string alias)
    {
        if (!string.IsNullOrWhiteSpace(to.GetValue<string>(alias))) return false;
        var value = from.GetValue<string>(alias);
        if (string.IsNullOrWhiteSpace(value)) return false;
        to.SetValue(alias, value);
        return true;
    }

    private void EnsureNodeTemplate(string contentTypeAlias, string templateAlias)
    {
        var node = contentService.GetRootContent().FirstOrDefault(c => c.ContentType.Alias == contentTypeAlias);
        if (node is null || node.TemplateId is not null) return;

        var template = fileService.GetTemplate(templateAlias);
        if (template is null) return;

        node.TemplateId = template.Id;
        Publish(node);
        logger.LogInformation("TicketingContentTypeSeeder: assigned template {Template} to '{Node}'.",
            templateAlias, node.Name);
    }

    private PropertyType Prop(IDataType dataType, string alias, string name) =>
        new(shortStringHelper, dataType, alias) { Name = name };

    private PropertyType PropWithHint(IDataType dataType, string alias, string name, string description) =>
        new(shortStringHelper, dataType, alias) { Name = name, Description = description };

    private void Publish(IContent content)
    {
        contentService.Save(content, SuperUser);
        contentService.Publish(content, new[] { "*" }, SuperUser);
    }

    private ITemplate? EnsureTemplate(string alias)
    {
        var existing = fileService.GetTemplate(alias);
        if (existing is not null) return existing;

        var viewPath = Path.Combine(hostEnvironment.ContentRootPath, "Views", $"{alias}.cshtml");
        if (!System.IO.File.Exists(viewPath))
        {
            logger.LogWarning("Template view {Path} not found; skipping template {Alias}.", viewPath, alias);
            return null;
        }
        var content = System.IO.File.ReadAllText(viewPath);
        return fileService.CreateTemplateWithIdentity(alias, alias, content, null, SuperUser);
    }

    private static void AssignTemplate(IContentType type, ITemplate? tpl)
    {
        if (tpl is null) return;
        type.AllowedTemplates = new[] { tpl };
        type.SetDefaultTemplate(tpl);
    }

    private IDataType EnsureDatePicker(List<IDataType> all, string name, string format)
    {
        var existing = all.FirstOrDefault(d => d.Name == name);
        if (existing is not null) return existing;

        if (!propertyEditors.TryGet("Umbraco.DateTime", out var editor))
            throw new InvalidOperationException("Umbraco.DateTime property editor not found.");

        var dt = new DataType(editor, serializer)
        {
            Name = name,
            EditorUiAlias = "Umb.PropertyEditorUi.DatePicker",
            DatabaseType = ValueStorageType.Date,
            ConfigurationData = new Dictionary<string, object> { ["format"] = format }
        };
        dataTypeService.Save(dt);
        all.Add(dt);
        return dt;
    }

    private IDataType EnsureToggle(List<IDataType> all)
    {
        const string name = "Ticketing Ja/Nein";
        var existing = all.FirstOrDefault(d => d.Name == name);
        if (existing is not null) return existing;

        if (!propertyEditors.TryGet("Umbraco.TrueFalse", out var editor))
            throw new InvalidOperationException("Umbraco.TrueFalse property editor not found.");

        var dt = new DataType(editor, serializer)
        {
            Name = name,
            EditorUiAlias = "Umb.PropertyEditorUi.Toggle",
            DatabaseType = ValueStorageType.Integer
        };
        dataTypeService.Save(dt);
        all.Add(dt);
        return dt;
    }

    private IDataType EnsureLabel(List<IDataType> all)
    {
        const string name = "Ticketing Link (Label)";
        var existing = all.FirstOrDefault(d => d.Name == name);
        if (existing is not null) return existing;

        if (!propertyEditors.TryGet("Umbraco.Label", out var editor))
            throw new InvalidOperationException("Umbraco.Label property editor not found.");

        var dt = new DataType(editor, serializer)
        {
            Name = name,
            EditorUiAlias = "Umb.PropertyEditorUi.Label",
            DatabaseType = ValueStorageType.Nvarchar,
            ConfigurationData = new Dictionary<string, object> { ["umbracoDataValueType"] = "STRING" }
        };
        dataTypeService.Save(dt);
        all.Add(dt);
        return dt;
    }

    private IDataType EnsureStatusDropdown(List<IDataType> all)
    {
        const string name = "Ticketing Status";
        var existing = all.FirstOrDefault(d => d.Name == name);
        if (existing is not null) return existing;

        if (!propertyEditors.TryGet("Umbraco.DropDown.Flexible", out var editor))
            throw new InvalidOperationException("Umbraco.DropDown.Flexible property editor not found.");

        var config = new Dictionary<string, object>
        {
            ["multiple"] = false,
            ["items"] = new List<string> { "Draft", "Open", "Intern", "Closed" }
        };

        var dt = new DataType(editor, serializer)
        {
            Name = name,
            EditorUiAlias = "Umb.PropertyEditorUi.Dropdown",
            DatabaseType = ValueStorageType.Nvarchar,
            ConfigurationData = config
        };
        dataTypeService.Save(dt);
        all.Add(dt);
        return dt;
    }

}
