using Microsoft.Data.SqlClient;
using RedAnts.Ticketing.Features.Admission.Infrastructure;
using RedAnts.Ticketing.Features.Catalog.Infrastructure;
using RedAnts.Ticketing.Features.Email.Infrastructure;
using RedAnts.Ticketing.Features.EventBundles.Infrastructure;
using RedAnts.Ticketing.Features.FlexTickets.Infrastructure;
using RedAnts.Ticketing.Features.MemberCards.Infrastructure;
using RedAnts.Ticketing.Features.Newsletter.Infrastructure;
using RedAnts.Ticketing.Features.Orders.Infrastructure;
using RedAnts.Ticketing.Features.Public.Infrastructure;
using RedAnts.Ticketing.Features.SeasonPasses.Infrastructure;
using RedAnts.Ticketing.Features.Tickets.Infrastructure;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Migrations;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Migrations.Upgrade;

namespace RedAnts.Ticketing.Infrastructure;

public class TicketingMigrationPlan : MigrationPlan
{
    public TicketingMigrationPlan() : base("Ticketing")
    {
        From(string.Empty).To<CreateTicketingSchema>("ticketing-schema");
        To<AddFlexTicketBundles>("ticketing-flextickets");
        To<AdjustMemberCardColumns>("membercards-reference-noprice");
        To<AddSeasonPriceTotalQuota>("seasonprices-total-quota");
        To<AddBuyerAndCreatorColumns>("buyer-creator-columns");
        To<AddCreatedByEmailColumns>("createdby-email-columns");
        To<AddFreeEntryUuid>("freeentry-uuid");
        To<AddSeasonPriceDualPricing>("seasonprices-dual-price");
        To<AddSeasonTicketDefaultColumns>("seasonprices-ticket-defaults");
        To<AddSeasonPassReference>("seasonpasses-reference");
        To<AddCategoryTimeWindows>("category-time-windows");
        To<AddEventTicketBundles>("eventticket-bundles");
        To<AddSalesFilterIndexes>("sales-filter-indexes");
        To<AddOrderPaymentColumns>("order-payment-columns");
        To<AddSeasonAddOnScope>("seasonaddons-scope");
        To<AddSeasonPriceDefaultTicketSalesQuota>("seasonprices-default-ticket-sales-quota");
        To<AddFreeEntryTypeQuotas>("freeentry-type-quotas");
        To<AddPriceTiers>("price-tiers");
        To<AddArticleGuids>("article-guids");
        To<AddSeasonAddOnInfoTexts>("seasonaddons-info-texts");
        To<AddOrderPaymentSource>("order-payment-source");
        To<AddSeasonAddOnTitleAndTiers>("seasonaddons-title-tiers");
        To<AddFreeEntryFixedCounts>("freeentry-fixed-counts");
        To<AddSeasonAddOnPromoOnly>("seasonaddons-promo-only");
        To<AddOrderNumberSequence>("order-number-sequence");
        To<AddOutboxEmails>("outbox-emails");
        To<AddMemberCardEmail>("membercard-email");
        To<AddSeasonAddOnRequireMobile>("seasonaddons-require-mobile");
        To<AddOrderAddOnDelivered>("orderaddons-delivered");
        To<AddSeasonPassBuyerEmail>("seasonpass-buyer-email");
        To<AddSeasonPassSaleStart>("seasonprices-pass-sale-start");
        To<AddRefundsAndJournal>("refunds-and-journal");
        To<AddPriceTierMinAge>("price-tier-min-age");
        To<AddPageViews>("pageviews");
        To<AddMemberCardAddress>("membercard-address");
        To<AddMemberCardAdmissions>("membercard-admissions");
        To<AddEventConversionRules>("event-conversion-rules");
        To<AddTicketOriginColumns>("ticket-origin-columns");
        To<AddEventConversionOnly>("event-conversion-only");
        To<AddFlexBoxOffice>("flex-box-office");
        To<AddFlexOriginBundle>("flex-origin-bundle");
        To<AddTicketHolderColumns>("ticket-holder-columns");
        To<AddTicketPrintSettings>("ticket-print-settings");
        To<BackfillTicketHoldersFromOrders>("backfill-ticket-holders");
        To<AddSessionCacheTable>("session-cache-table");
        To<AddCapacityReservations>("capacity-reservations");
        To<SplitCompanyMemberCategory>("member-card-company-category");
        To<AddPerformanceIndexes>("performance-indexes");
        To<ConvertTimestampsToDateTimeOffset>("timestamps-datetimeoffset");
        To<AddTicketCustomName>("ticket-custom-name");
        To<AddTicketEmailIndexes>("ticket-email-indexes");
        To<AddTicketPrintOffset>("ticket-print-offset");
        To<AddEventComboTiers>("event-combo-tiers");
        To<AddPartnerClubAdmission>("partner-club-admission");
    }
}

public class AddPartnerClubAdmission(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (TableExists("TicketEventFreeEntryQuotas"))
        {
            if (!ColumnExists("TicketEventFreeEntryQuotas", "PartnerQuota"))
                Alter.Table("TicketEventFreeEntryQuotas").AddColumn("PartnerQuota").AsInt32().Nullable().Do();
            if (!ColumnExists("TicketEventFreeEntryQuotas", "PartnerFixed"))
                Alter.Table("TicketEventFreeEntryQuotas").AddColumn("PartnerFixed").AsInt32().Nullable().Do();
            if (!ColumnExists("TicketEventFreeEntryQuotas", "PartnerCodes"))
                Alter.Table("TicketEventFreeEntryQuotas").AddColumn("PartnerCodes").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        }

        if (TableExists("TicketEventFreeEntries") && !ColumnExists("TicketEventFreeEntries", "PartnerCode"))
        {
            Alter.Table("TicketEventFreeEntries").AddColumn("PartnerCode").AsString(64).Nullable().Do();
            Database.Execute(
                "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_TicketEventFreeEntries_PartnerCode' "
                + "AND object_id = OBJECT_ID('TicketEventFreeEntries')) "
                + "CREATE NONCLUSTERED INDEX [IX_TicketEventFreeEntries_PartnerCode] ON [TicketEventFreeEntries] ([PartnerCode])");
        }

        return Task.CompletedTask;
    }
}

public class AddEventComboTiers(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("EventPriceCategories")) return Task.CompletedTask;
        if (!ColumnExists("EventPriceCategories", "PartnerEventId"))
            Alter.Table("EventPriceCategories").AddColumn("PartnerEventId").AsInt32().Nullable().Do();
        if (!ColumnExists("EventPriceCategories", "PartnerPrice"))
            Alter.Table("EventPriceCategories").AddColumn("PartnerPrice").AsDecimal(20, 2).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddTicketEmailIndexes(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        EnsureIndex("EventTickets", "Email");
        EnsureIndex("SeasonSingleTickets", "BuyerEmail");
        EnsureIndex("SeasonPasses", "BuyerEmail");
        EnsureIndex("MembershipCards", "Email");
        return Task.CompletedTask;
    }

    private void EnsureIndex(string table, string column)
    {
        if (!TableExists(table) || !ColumnExists(table, column)) return;
        var index = $"IX_{table}_{column}";
        Database.Execute(
            $"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = '{index}' AND object_id = OBJECT_ID('{table}')) " +
            $"CREATE NONCLUSTERED INDEX [{index}] ON [{table}] ([{column}])");
    }
}

public class AddTicketCustomName(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        foreach (var table in new[] { "EventTickets", "SeasonSingleTickets", "SeasonPasses", "MembershipCards" })
            if (TableExists(table) && !ColumnExists(table, "CustomName"))
                Alter.Table(table).AddColumn("CustomName").AsString(120).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class SplitCompanyMemberCategory(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (TableExists("MembershipCards"))
            Database.Execute("UPDATE MembershipCards SET Category = 2 WHERE Category = 1 AND Company IS NOT NULL AND LTRIM(RTRIM(Company)) <> ''");
        return Task.CompletedTask;
    }
}

public class AddCapacityReservations(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddCounter("EventPrices", "Reserved");
        AddCounter("EventPrices", "Version");
        AddCounter("EventPriceCategories", "Reserved");
        AddCounter("SeasonPrices", "Reserved");
        AddCounter("SeasonPrices", "Version");
        AddCounter("SeasonPriceCategories", "Reserved");
        return Task.CompletedTask;
    }

    private void AddCounter(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Database.Execute($"ALTER TABLE [{table}] ADD [{column}] int NOT NULL CONSTRAINT [DF_{table}_{column}] DEFAULT 0");
    }
}

public class AddSessionCacheTable(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists(SessionCacheSchema.TableName))
            Database.Execute(SessionCacheSchema.CreateTableSql);
        return Task.CompletedTask;
    }
}

public class AddFlexOriginBundle(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonSingleTickets", "OriginBundleId"))
            Alter.Table("SeasonSingleTickets").AddColumn("OriginBundleId").AsInt32().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddFlexBoxOffice(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonSingleTickets", "BoxOffice"))
            Alter.Table("SeasonSingleTickets").AddColumn("BoxOffice").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        return Task.CompletedTask;
    }
}

public class AddTicketHolderColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddString("EventTickets", "Salutation", 50);
        AddDate("EventTickets", "Birthday");
        AddString("EventTickets", "Email", 200);
        AddAddress("EventTickets");

        AddString("SeasonPasses", "Salutation", 50);
        AddDate("SeasonPasses", "Birthday");
        AddAddress("SeasonPasses");

        AddInt("SeasonSingleTickets", "BuyerType");
        AddString("SeasonSingleTickets", "BuyerFirstName", 100);
        AddString("SeasonSingleTickets", "BuyerLastName", 100);
        AddString("SeasonSingleTickets", "BuyerCompany", 200);
        AddString("SeasonSingleTickets", "BuyerEmail", 200);
        AddString("SeasonSingleTickets", "Salutation", 50);
        AddDate("SeasonSingleTickets", "Birthday");
        AddAddress("SeasonSingleTickets");
        return Task.CompletedTask;
    }

    private void AddAddress(string table)
    {
        AddString(table, "Street", 200);
        AddString(table, "AddressLine2", 200);
        AddString(table, "PostalCode", 20);
        AddString(table, "City", 100);
        AddString(table, "Country", 100);
        AddString(table, "Phone", 50);
    }

    private void AddString(string table, string column, int length)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsString(length).Nullable().Do();
    }

    private void AddInt(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsInt32().Nullable().Do();
    }

    private void AddDate(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsDateTime().Nullable().Do();
    }
}

public class AddTicketPrintSettings(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("TicketPrintSettings"))
            Create.Table<TicketPrintSettingsRecord>().Do();
        else if (!ColumnExists("TicketPrintSettings", "NameAlign"))
            Alter.Table("TicketPrintSettings").AddColumn("NameAlign").AsInt32().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddTicketPrintOffset(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("TicketPrintSettings")) return Task.CompletedTask;
        if (!ColumnExists("TicketPrintSettings", "OffsetXMm"))
            Alter.Table("TicketPrintSettings").AddColumn("OffsetXMm").AsDecimal(20, 2).Nullable().Do();
        if (!ColumnExists("TicketPrintSettings", "OffsetYMm"))
            Alter.Table("TicketPrintSettings").AddColumn("OffsetYMm").AsDecimal(20, 2).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class BackfillTicketHoldersFromOrders(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        var isSqlite = Database.DatabaseType.GetType().Name.Contains("SQLite", StringComparison.OrdinalIgnoreCase);
        if (isSqlite) return Task.CompletedTask;

        Backfill("EventTickets", "Email");
        Backfill("SeasonPasses", "BuyerEmail");
        Backfill("SeasonSingleTickets", "BuyerEmail");
        return Task.CompletedTask;
    }

    private void Backfill(string table, string emailColumn)
    {
        Execute.Sql($@"
            UPDATE t SET
                BuyerType = COALESCE(t.BuyerType, o.BillingType),
                BuyerFirstName = COALESCE(t.BuyerFirstName, o.BillingFirstName),
                BuyerLastName = COALESCE(t.BuyerLastName, o.BillingLastName),
                BuyerCompany = COALESCE(t.BuyerCompany, o.BillingCompany),
                {emailColumn} = COALESCE(t.{emailColumn}, o.BillingEmail),
                Street = COALESCE(t.Street, o.BillingStreet),
                AddressLine2 = COALESCE(t.AddressLine2, o.BillingAddressLine2),
                PostalCode = COALESCE(t.PostalCode, o.BillingPostalCode),
                City = COALESCE(t.City, o.BillingCity),
                Country = COALESCE(t.Country, o.BillingCountry),
                Phone = COALESCE(t.Phone, o.BillingPhone)
            FROM {table} t
            INNER JOIN Orders o ON o.Id = t.OrderId
            WHERE t.OrderId IS NOT NULL").Do();
    }
}

public class AddEventConversionOnly(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("EventPrices", "ConversionOnly"))
            Alter.Table("EventPrices").AddColumn("ConversionOnly").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        return Task.CompletedTask;
    }
}

public class AddEventConversionRules(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("EventConversionRules"))
            Create.Table<EventConversionRuleRecord>().Do();
        return Task.CompletedTask;
    }
}

public class AddTicketOriginColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddOrigin("EventTickets");
        AddOrigin("TicketEventVisits");
        return Task.CompletedTask;
    }

    private void AddOrigin(string table)
    {
        if (!ColumnExists(table, "OriginType"))
            Alter.Table(table).AddColumn("OriginType").AsInt32().Nullable().Do();
        if (!ColumnExists(table, "OriginCardUuid"))
            Alter.Table(table).AddColumn("OriginCardUuid").AsString(36).Nullable().Do();
    }
}

public class AddMemberCardAdmissions(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("MembershipCards", "Admissions"))
            Alter.Table("MembershipCards").AddColumn("Admissions").AsInt32().NotNullable().WithDefaultValue(1).Do();
        return Task.CompletedTask;
    }
}

public class AddMemberCardAddress(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddString("Salutation", 50);
        AddString("Company", 200);
        AddString("Street", 200);
        AddString("AddressLine2", 200);
        AddString("PostalCode", 20);
        AddString("City", 100);
        AddString("Country", 100);
        AddString("Phone", 50);
        return Task.CompletedTask;
    }

    private void AddString(string column, int length)
    {
        if (ColumnExists("MembershipCards", column)) return;
        Alter.Table("MembershipCards").AddColumn(column).AsString(length).Nullable().Do();
    }
}

public class AddPageViews(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("PageViews")) Create.Table<PageViewRecord>().Do();
        return Task.CompletedTask;
    }
}

public class AddPriceTierMinAge(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPriceTiers", "MinAge"))
            Alter.Table("SeasonPriceTiers").AddColumn("MinAge").AsInt32().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddRefundsAndJournal(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("OrderRefunds")) Create.Table<OrderRefundRecord>().Do();
        if (!TableExists("AccountingJournal")) Create.Table<AccountingJournalRecord>().Do();

        var isSqlite = Database.DatabaseType.GetType().Name.Contains("SQLite", StringComparison.OrdinalIgnoreCase);
        if (isSqlite) return Task.CompletedTask;

        EnsureSequence("RefundNumberSeq");
        EnsureSequence("JournalSeq");
        return Task.CompletedTask;
    }

    private void EnsureSequence(string name)
    {
        var exists = Database.ExecuteScalar<int>("SELECT COUNT(*) FROM sys.sequences WHERE name = @0", name);
        if (exists > 0) return;
        Execute.Sql($"CREATE SEQUENCE {name} AS bigint START WITH 1 INCREMENT BY 1").Do();
    }
}

public class AddSeasonPassSaleStart(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPriceCategories", "PassAvailableFrom"))
            Alter.Table("SeasonPriceCategories").AddColumn("PassAvailableFrom").AsDateTime().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddMemberCardEmail(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("MembershipCards", "Email"))
            Alter.Table("MembershipCards").AddColumn("Email").AsString(200).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddSeasonPassBuyerEmail(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPasses", "BuyerEmail"))
            Alter.Table("SeasonPasses").AddColumn("BuyerEmail").AsString(200).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddOrderAddOnDelivered(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("OrderAddOns", "Delivered"))
            Alter.Table("OrderAddOns").AddColumn("Delivered").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        return Task.CompletedTask;
    }
}

public class AddOutboxEmails(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("OutboxEmails"))
            Create.Table<OutboxEmailRecord>().Do();
        return Task.CompletedTask;
    }
}

public class AddSeasonAddOnRequireMobile(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonAddOns", "RequireMobileNumber"))
            Alter.Table("SeasonAddOns").AddColumn("RequireMobileNumber").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        return Task.CompletedTask;
    }
}

public class AddOrderNumberSequence(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        var isSqlite = Database.DatabaseType.GetType().Name.Contains("SQLite", StringComparison.OrdinalIgnoreCase);
        if (isSqlite) return Task.CompletedTask;

        var exists = Database.ExecuteScalar<int>("SELECT COUNT(*) FROM sys.sequences WHERE name = 'OrderNumberSeq'");
        if (exists > 0) return Task.CompletedTask;

        var maxSuffix = Database.ExecuteScalar<int?>("SELECT MAX(TRY_CONVERT(int, RIGHT(OrderNumber, 6))) FROM Orders") ?? 0;
        var start = maxSuffix + 1;
        Execute.Sql($"CREATE SEQUENCE OrderNumberSeq AS bigint START WITH {start} INCREMENT BY 1").Do();

        return Task.CompletedTask;
    }
}

public class AddSeasonAddOnPromoOnly(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonAddOns", "PromoOnly"))
            Alter.Table("SeasonAddOns").AddColumn("PromoOnly").AsBoolean().NotNullable().WithDefaultValue(false).Do();
        return Task.CompletedTask;
    }
}

public class AddFreeEntryFixedCounts(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddInt("SuFixed");
        AddInt("PlayerFixed");
        AddInt("StaffFixed");
        AddInt("OfficialFixed");
        AddInt("ChildFixed");
        AddInt("HelperFixed");
        return Task.CompletedTask;
    }

    private void AddInt(string column)
    {
        if (ColumnExists("TicketEventFreeEntryQuotas", column)) return;
        Alter.Table("TicketEventFreeEntryQuotas").AddColumn(column).AsInt32().Nullable().Do();
    }
}

public class AddOrderPaymentSource(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("Orders", "PaymentSource"))
            Alter.Table("Orders").AddColumn("PaymentSource").AsInt32().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddArticleGuids(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddGuid("EventPriceCategories");
        AddGuid("SeasonPriceCategories");
        AddGuid("SeasonAddOns");
        return Task.CompletedTask;
    }

    private void AddGuid(string table)
    {
        if (!ColumnExists(table, "ArticleGuid"))
            Alter.Table(table).AddColumn("ArticleGuid").AsGuid().Nullable().Do();
        Execute.Sql($"UPDATE {table} SET ArticleGuid = NEWID() WHERE ArticleGuid IS NULL").Do();
    }
}

public class AddSeasonAddOnInfoTexts(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddText("InfoBeforePurchase");
        AddText("InfoAfterPurchase");
        return Task.CompletedTask;

        void AddText(string column)
        {
            if (ColumnExists("SeasonAddOns", column)) return;
            Alter.Table("SeasonAddOns").AddColumn(column).AsString(2000).Nullable().Do();
        }
    }
}

public class AddSeasonAddOnTitleAndTiers(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddText("LongTitle");
        AddText("AllowedTierIds");
        return Task.CompletedTask;

        void AddText(string column)
        {
            if (ColumnExists("SeasonAddOns", column)) return;
            Alter.Table("SeasonAddOns").AddColumn(column).AsString(500).Nullable().Do();
        }
    }
}

public class AddSeasonPriceDefaultTicketSalesQuota(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPrices", "DefaultTicketSalesQuota"))
            Alter.Table("SeasonPrices").AddColumn("DefaultTicketSalesQuota").AsInt32().Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddFreeEntryTypeQuotas(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddInt("PlayerQuota");
        AddInt("StaffQuota");
        AddInt("OfficialQuota");
        AddInt("ChildQuota");
        AddInt("HelperQuota");
        return Task.CompletedTask;
    }

    private void AddInt(string column)
    {
        if (ColumnExists("TicketEventFreeEntryQuotas", column)) return;
        Alter.Table("TicketEventFreeEntryQuotas").AddColumn(column).AsInt32().Nullable().Do();
    }
}

public class AddPriceTiers(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("SeasonPriceTiers"))
            Create.Table<SeasonPriceTierRecord>().Do();
        else
            AddInt("SeasonPriceTiers", "LegacyCategory");

        AddInt("EventPriceCategories", "TierId");
        AddInt("SeasonPriceCategories", "TierId");
        AddInt("EventTickets", "TierId");
        AddInt("SeasonSingleTickets", "TierId");
        AddInt("SeasonPasses", "TierId");
        AddInt("OrderAddOns", "TierId");

        return Task.CompletedTask;
    }

    private void AddInt(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsInt32().Nullable().Do();
    }
}

public class AddOrderPaymentColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("Orders", "PayrexxGatewayId"))
            Alter.Table("Orders").AddColumn("PayrexxGatewayId").AsString(100).Nullable().Do();

        if (!ColumnExists("Orders", "FulfillmentPayload"))
            Execute.Sql("ALTER TABLE Orders ADD FulfillmentPayload NVARCHAR(MAX) NULL").Do();

        return Task.CompletedTask;
    }
}

public class AddSeasonAddOnScope(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonAddOns", "Scope"))
            Alter.Table("SeasonAddOns").AddColumn("Scope").AsInt32().NotNullable().WithDefaultValue(0).Do();
        return Task.CompletedTask;
    }
}

public class AddSalesFilterIndexes(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        EnsureIndex("EventTickets", "IX_EventTickets_EventId", "EventId");
        EnsureIndex("EventTickets", "IX_EventTickets_BundleId", "BundleId");
        EnsureIndex("SeasonSingleTickets", "IX_SeasonSingleTickets_SeasonId", "SeasonId");
        EnsureIndex("SeasonPasses", "IX_SeasonPasses_SeasonId", "SeasonId");
        EnsureIndex("MembershipCards", "IX_MembershipCards_SeasonId", "SeasonId");
        return Task.CompletedTask;
    }

    private void EnsureIndex(string table, string indexName, string columns)
    {
        Execute.Sql(
            $"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = '{indexName}' AND object_id = OBJECT_ID('{table}')) " +
            $"CREATE NONCLUSTERED INDEX {indexName} ON {table} ({columns})").Do();
    }
}

public class AddPerformanceIndexes(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        // Sargable seek for the public "my tickets" lookup (Orders grows with every sale; the
        // query filter was made sargable by dropping LOWER() and relying on the case-insensitive
        // default collation).
        EnsureIndex("Orders", "IX_Orders_BillingEmail", "BillingEmail");

        // The outbox drain runs continuously: seek pending rows in due order in one step instead of
        // filtering the low-cardinality Status index and sorting. The CreatedAt index serves the
        // admin outbox list ordering.
        EnsureIndex("OutboxEmails", "IX_OutboxEmails_Status_NextAttemptAt", "Status, NextAttemptAt");
        EnsureIndex("OutboxEmails", "IX_OutboxEmails_CreatedAt", "CreatedAt");

        // Reference (bundle) lookups on the two reference-carrying ticket tables.
        EnsureIndex("MembershipCards", "IX_MembershipCards_Reference", "Reference");
        EnsureIndex("SeasonPasses", "IX_SeasonPasses_Reference", "Reference");
        return Task.CompletedTask;
    }

    private void EnsureIndex(string table, string indexName, string columns)
    {
        Execute.Sql(
            $"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = '{indexName}' AND object_id = OBJECT_ID('{table}')) " +
            $"CREATE NONCLUSTERED INDEX {indexName} ON {table} ({columns})").Do();
    }
}

public class AddEventTicketBundles(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("EventTicketBundles"))
            Create.Table<EventTicketBundleRecord>().Do();

        if (!ColumnExists("EventTickets", "BundleId"))
            Alter.Table("EventTickets").AddColumn("BundleId").AsInt32().Nullable().Do();

        return Task.CompletedTask;
    }
}

public class AddCategoryTimeWindows(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddDate("EventPriceCategories", "AvailableUntil");
        AddDate("SeasonPriceCategories", "PassAvailableUntil");
        AddDate("SeasonPriceCategories", "TicketAvailableUntil");
        return Task.CompletedTask;
    }

    private void AddDate(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsDateTime().Nullable().Do();
    }
}

public class AddSeasonPassReference(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPasses", "Reference"))
            Alter.Table("SeasonPasses").AddColumn("Reference").AsString(100).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class CreateTicketingSchema(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        EnsureTable<OrderRecord>("Orders");
        EnsureTable<EventTicketRecord>("EventTickets");
        EnsureTable<SeasonSingleTicketRecord>("SeasonSingleTickets");
        EnsureTable<SeasonPassRecord>("SeasonPasses");
        EnsureTable<MemberCardRecord>("MembershipCards");
        EnsureTable<EventVisitRecord>("TicketEventVisits");
        EnsureTable<EventVisitLogRecord>("TicketEventVisitsLogs");
        EnsureTable<EventFreeEntryRecord>("TicketEventFreeEntries");
        EnsureTable<EventFreeEntryQuotaRecord>("TicketEventFreeEntryQuotas");
        EnsureTable<OrderStatusLogRecord>("OrderStatusLogs");
        EnsureTable<NewsletterSignupRecord>("NewsletterSignups");
        EnsureTable<OrderAddOnRecord>("OrderAddOns");
        EnsureTable<OrderItemRecord>("OrderItems");
        EnsureTable<OrderRefundRecord>("OrderRefunds");
        EnsureTable<AccountingJournalRecord>("AccountingJournal");
        EnsureTable<PageViewRecord>("PageViews");

        EnsureTable<FlexTicketBundleRecord>("FlexTicketBundles");
        EnsureTable<EventTicketBundleRecord>("EventTicketBundles");

        EnsureTable<EventPriceRecord>("EventPrices");
        EnsureTable<EventPriceCategoryRecord>("EventPriceCategories");
        EnsureTable<SeasonPriceRecord>("SeasonPrices");
        EnsureTable<SeasonPriceTierRecord>("SeasonPriceTiers");
        EnsureTable<SeasonPriceCategoryRecord>("SeasonPriceCategories");
        EnsureTable<SeasonAddOnRecord>("SeasonAddOns");

        return Task.CompletedTask;
    }

    private void EnsureTable<T>(string tableName) where T : class
    {
        if (!TableExists(tableName)) Create.Table<T>().Do();
    }
}

public class AddFlexTicketBundles(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!TableExists("FlexTicketBundles"))
            Create.Table<FlexTicketBundleRecord>().Do();

        if (!ColumnExists("SeasonSingleTickets", "BundleId"))
            Alter.Table("SeasonSingleTickets").AddColumn("BundleId").AsInt32().Nullable().Do();

        return Task.CompletedTask;
    }
}

public class AdjustMemberCardColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("MembershipCards", "Reference"))
            Alter.Table("MembershipCards").AddColumn("Reference").AsString(100).Nullable().Do();

        if (ColumnExists("MembershipCards", "Price"))
            Delete.Column("Price").FromTable("MembershipCards").Do();

        return Task.CompletedTask;
    }
}

public class AddSeasonPriceTotalQuota(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPrices", "TotalSalesQuota"))
            Alter.Table("SeasonPrices").AddColumn("TotalSalesQuota").AsInt32().Nullable().Do();

        return Task.CompletedTask;
    }
}

public class AddBuyerAndCreatorColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        // Buyer (Privatperson/Firma) on the sold items and "created by" on every kind. All nullable,
        // so existing rows need no default. Idempotent: each column is added only when missing.
        AddInt("EventTickets", "BuyerType");
        AddString("EventTickets", "BuyerFirstName", 100);
        AddString("EventTickets", "BuyerLastName", 100);
        AddString("EventTickets", "BuyerCompany", 200);
        AddString("EventTickets", "CreatedByName", 200);

        AddInt("SeasonPasses", "BuyerType");
        AddString("SeasonPasses", "BuyerFirstName", 100);
        AddString("SeasonPasses", "BuyerLastName", 100);
        AddString("SeasonPasses", "BuyerCompany", 200);
        AddString("SeasonPasses", "CreatedByName", 200);

        AddInt("Orders", "BillingType");
        AddString("Orders", "BillingCompany", 200);

        AddString("MembershipCards", "CreatedByName", 200);
        AddString("FlexTicketBundles", "CreatedByName", 200);

        return Task.CompletedTask;
    }

    private void AddInt(string table, string column)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsInt32().Nullable().Do();
    }

    private void AddString(string table, string column, int length)
    {
        if (ColumnExists(table, column)) return;
        Alter.Table(table).AddColumn(column).AsString(length).Nullable().Do();
    }
}

public class AddCreatedByEmailColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        AddEmail("EventTickets");
        AddEmail("SeasonPasses");
        AddEmail("MembershipCards");
        AddEmail("FlexTicketBundles");
        return Task.CompletedTask;
    }

    private void AddEmail(string table)
    {
        if (ColumnExists(table, "CreatedByEmail")) return;
        Alter.Table(table).AddColumn("CreatedByEmail").AsString(200).Nullable().Do();
    }
}

public class AddFreeEntryUuid(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (ColumnExists("TicketEventVisits", "Uuid")) return Task.CompletedTask;
        Alter.Table("TicketEventVisits").AddColumn("Uuid").AsString(36).Nullable().Do();
        return Task.CompletedTask;
    }
}

public class AddSeasonPriceDualPricing(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPriceCategories", "TicketPrice"))
            Alter.Table("SeasonPriceCategories").AddColumn("TicketPrice").AsDecimal(20, 2).Nullable().Do();

        if (!ColumnExists("SeasonPriceCategories", "Offered"))
            Alter.Table("SeasonPriceCategories").AddColumn("Offered").AsBoolean().Nullable().Do();

        return Task.CompletedTask;
    }
}

public class AddSeasonTicketDefaultColumns(IMigrationContext context) : AsyncMigrationBase(context)
{
    protected override Task MigrateAsync()
    {
        if (!ColumnExists("SeasonPriceCategories", "TicketOffered"))
        {
            Alter.Table("SeasonPriceCategories").AddColumn("TicketOffered").AsBoolean().Nullable().Do();
            Execute.Sql("UPDATE SeasonPriceCategories SET TicketOffered = Offered WHERE TicketOffered IS NULL").Do();
        }

        if (!ColumnExists("SeasonPriceCategories", "TicketQuota"))
            Alter.Table("SeasonPriceCategories").AddColumn("TicketQuota").AsInt32().Nullable().Do();

        return Task.CompletedTask;
    }
}

public class TicketingMigrationComponent(
    ICoreScopeProvider scopeProvider,
    IMigrationPlanExecutor migrationPlanExecutor,
    IKeyValueService keyValueService,
    IRuntimeState runtimeState,
    IConfiguration config,
    ILogger<TicketingMigrationComponent> logger) : IAsyncComponent
{
    private const string ForceTokenKey = "RedAnts.Ticketing.Migrations.ForceToken";

    public async Task InitializeAsync(bool isMainDom, CancellationToken cancellationToken)
    {
        if (runtimeState.Level < RuntimeLevel.Run) return;
        if (!config.GetValue<bool>("Migrations:RunAtBoot") && !config.GetValue<bool>("Migrations:RunNow")) return;

        var upgrader = new Upgrader(new TicketingMigrationPlan());
        ResetStateWhenForced(upgrader);
        new MigrationStateCheck(keyValueService, logger).EnsureStoredStateIsKnown(upgrader, DatabaseName());
        await upgrader.ExecuteAsync(migrationPlanExecutor, scopeProvider, keyValueService);
    }

    private void ResetStateWhenForced(Upgrader upgrader)
    {
        var forceToken = config["Migrations:ForceToken"];
        if (string.IsNullOrWhiteSpace(forceToken)) return;
        if (string.Equals(keyValueService.GetValue(ForceTokenKey), forceToken, StringComparison.Ordinal)) return;

        keyValueService.SetValue(upgrader.StateValueKey, string.Empty);
        keyValueService.SetValue(ForceTokenKey, forceToken);
    }

    private string DatabaseName()
    {
        var dsn = new SqlConnectionStringBuilder(config.GetConnectionString(Constants.System.UmbracoConnectionName));
        return dsn.InitialCatalog is { Length: > 0 } name ? name : dsn.DataSource;
    }

    public Task TerminateAsync(bool isMainDom, CancellationToken cancellationToken) => Task.CompletedTask;
}

public class ConvertTimestampsToDateTimeOffset(IMigrationContext context) : AsyncMigrationBase(context)
{
    private const string SwissZone = "W. Europe Standard Time";

    private static readonly (string Table, string Column)[] Timestamps =
    [
        ("Orders", "CreatedAt"), ("Orders", "PaidAt"),
        ("EventTickets", "CreatedAt"), ("SeasonSingleTickets", "CreatedAt"), ("SeasonPasses", "CreatedAt"),
        ("MembershipCards", "CreatedAt"), ("Helpers", "CreatedAt"),
        ("EventTicketBundles", "CreatedAt"), ("FlexTicketBundles", "CreatedAt"),
        ("OrderRefunds", "CreatedAt"), ("AccountingJournal", "OccurredAt"), ("AccountingJournal", "CreatedAt"),
        ("OrderStatusLogs", "OccurredAt"),
        ("NewsletterSignups", "SignedUpAt"), ("NewsletterSignups", "TransferredAt"),
        ("TicketEventVisits", "CreatedAt"), ("TicketEventVisitsLogs", "OccurredAt"),
        ("OutboxEmails", "CreatedAt"), ("OutboxEmails", "NextAttemptAt"), ("OutboxEmails", "SentAt"),
        ("PageViews", "OccurredAt")
    ];

    protected override Task MigrateAsync()
    {
        foreach (var (table, column) in Timestamps) Convert(table, column);
        return Task.CompletedTask;
    }

    private void Convert(string table, string column)
    {
        if (!TableExists(table) || !ColumnExists(table, column)) return;
        var current = Database.Fetch<ColumnRow>(
            "SELECT TYPE_NAME(system_type_id) AS TypeName, is_nullable AS IsNullable FROM sys.columns WHERE object_id = OBJECT_ID(@0) AND name = @1",
            table, column).FirstOrDefault();
        if (current is null || string.Equals(current.TypeName, "datetimeoffset", StringComparison.OrdinalIgnoreCase)) return;

        var indexes = IndexesIncluding(table, column);
        foreach (var index in indexes)
            Database.Execute($"DROP INDEX [{index.Name}] ON [{table}]");
        foreach (var constraint in DefaultConstraintsOn(table, column))
            Database.Execute($"ALTER TABLE [{table}] DROP CONSTRAINT [{constraint}]");

        var nullability = current.IsNullable ? "NULL" : "NOT NULL";
        Database.Execute($"ALTER TABLE [{table}] ALTER COLUMN [{column}] datetimeoffset(7) {nullability}");
        Database.Execute($"UPDATE [{table}] SET [{column}] = [{column}] AT TIME ZONE '{SwissZone}' WHERE [{column}] IS NOT NULL");

        foreach (var index in indexes)
            Database.Execute(index.CreateSql(table));
    }

    private List<IndexRow> IndexesIncluding(string table, string column) =>
        Database.Fetch<IndexRow>(@"
            SELECT i.name AS Name, i.is_unique AS IsUnique,
                   STRING_AGG(CASE WHEN ic.is_included_column = 0
                       THEN QUOTENAME(c.name) + CASE WHEN ic.is_descending_key = 1 THEN ' DESC' ELSE '' END END, ', ')
                       WITHIN GROUP (ORDER BY ic.key_ordinal) AS KeyColumns,
                   STRING_AGG(CASE WHEN ic.is_included_column = 1 THEN QUOTENAME(c.name) END, ', ') AS IncludedColumns
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
            WHERE i.object_id = OBJECT_ID(@0) AND i.type > 0 AND i.is_primary_key = 0 AND i.is_unique_constraint = 0
              AND EXISTS (SELECT 1 FROM sys.index_columns x JOIN sys.columns xc ON xc.object_id = x.object_id AND xc.column_id = x.column_id
                          WHERE x.object_id = i.object_id AND x.index_id = i.index_id AND xc.name = @1)
            GROUP BY i.name, i.is_unique", table, column);

    private List<string> DefaultConstraintsOn(string table, string column) =>
        Database.Fetch<string>(@"
            SELECT dc.name FROM sys.default_constraints dc
            JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
            WHERE dc.parent_object_id = OBJECT_ID(@0) AND c.name = @1", table, column);

    public class ColumnRow
    {
        public string TypeName { get; set; } = "";
        public bool IsNullable { get; set; }
    }

    public class IndexRow
    {
        public string Name { get; set; } = "";
        public bool IsUnique { get; set; }
        public string KeyColumns { get; set; } = "";
        public string? IncludedColumns { get; set; }

        public string CreateSql(string table)
        {
            var unique = IsUnique ? "UNIQUE " : "";
            var include = string.IsNullOrEmpty(IncludedColumns) ? "" : $" INCLUDE ({IncludedColumns})";
            return $"CREATE {unique}NONCLUSTERED INDEX [{Name}] ON [{table}] ({KeyColumns}){include}";
        }
    }
}
