using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;

namespace RedAnts.Ticketing.Features.Catalog.Infrastructure;

[TableName("EventPrices")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class EventPriceRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("EventId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.UniqueNonClustered)] public int EventId { get; set; }
    [Column("TotalSalesQuota")] [NullSetting(NullSetting = NullSettings.Null)] public int? TotalSalesQuota { get; set; }
    [Column("AdmissionQuota")] [NullSetting(NullSetting = NullSettings.Null)] public int? AdmissionQuota { get; set; }
    [Column("ConversionOnly")] [NullSetting(NullSetting = NullSettings.NotNull)] public bool ConversionOnly { get; set; }
    [Column("Reserved")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Reserved { get; set; }
    [Column("Version")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Version { get; set; }
}

[TableName("EventPriceCategories")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class EventPriceCategoryRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("EventPriceId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.NonClustered)] public int EventPriceId { get; set; }
    [Column("Category")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Category { get; set; }
    [Column("TierId")] [NullSetting(NullSetting = NullSettings.Null)] [Index(IndexTypes.NonClustered)] public int? TierId { get; set; }
    [Column("SalePrice")] [NullSetting(NullSetting = NullSettings.NotNull)] public decimal SalePrice { get; set; }
    [Column("Quota")] [NullSetting(NullSetting = NullSettings.Null)] public int? Quota { get; set; }
    [Column("AvailableUntil")] [NullSetting(NullSetting = NullSettings.Null)] public DateTime? AvailableUntil { get; set; }
    [Column("ArticleGuid")] [NullSetting(NullSetting = NullSettings.Null)] public Guid? ArticleGuid { get; set; }
    [Column("Reserved")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Reserved { get; set; }
    [Column("PartnerEventId")] [NullSetting(NullSetting = NullSettings.Null)] public int? PartnerEventId { get; set; }
    [Column("PartnerPrice")] [NullSetting(NullSetting = NullSettings.Null)] public decimal? PartnerPrice { get; set; }
}

[TableName("SeasonPrices")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class SeasonPriceRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("SeasonId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.UniqueNonClustered)] public int SeasonId { get; set; }
    [Column("TotalSalesQuota")] [NullSetting(NullSetting = NullSettings.Null)] public int? TotalSalesQuota { get; set; }
    [Column("DefaultTicketSalesQuota")] [NullSetting(NullSetting = NullSettings.Null)] public int? DefaultTicketSalesQuota { get; set; }
    [Column("Reserved")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Reserved { get; set; }
    [Column("Version")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Version { get; set; }
}

[TableName("SeasonAddOns")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class SeasonAddOnRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("SeasonId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.NonClustered)] public int SeasonId { get; set; }
    [Column("Label")] [NullSetting(NullSetting = NullSettings.NotNull)] [Length(200)] public string Label { get; set; } = "";
    [Column("Price")] [NullSetting(NullSetting = NullSettings.NotNull)] public decimal Price { get; set; }
    [Column("Active")] [NullSetting(NullSetting = NullSettings.NotNull)] public bool Active { get; set; }
    [Column("SortOrder")] [NullSetting(NullSetting = NullSettings.NotNull)] public int SortOrder { get; set; }
    [Column("Scope")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Scope { get; set; }
    [Column("ArticleGuid")] [NullSetting(NullSetting = NullSettings.Null)] public Guid? ArticleGuid { get; set; }
    [Column("InfoBeforePurchase")] [NullSetting(NullSetting = NullSettings.Null)] [Length(2000)] public string? InfoBeforePurchase { get; set; }
    [Column("InfoAfterPurchase")] [NullSetting(NullSetting = NullSettings.Null)] [Length(2000)] public string? InfoAfterPurchase { get; set; }
    [Column("LongTitle")] [NullSetting(NullSetting = NullSettings.Null)] [Length(500)] public string? LongTitle { get; set; }
    [Column("AllowedTierIds")] [NullSetting(NullSetting = NullSettings.Null)] [Length(500)] public string? AllowedTierIds { get; set; }
    [Column("PromoOnly")] [NullSetting(NullSetting = NullSettings.NotNull)] public bool PromoOnly { get; set; }
    [Column("RequireMobileNumber")] [NullSetting(NullSetting = NullSettings.NotNull)] public bool RequireMobileNumber { get; set; }
}

[TableName("SeasonPriceTiers")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class SeasonPriceTierRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("SeasonId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.NonClustered)] public int SeasonId { get; set; }
    [Column("Name")] [NullSetting(NullSetting = NullSettings.NotNull)] [Length(200)] public string Name { get; set; } = "";
    [Column("MinAge")] [NullSetting(NullSetting = NullSettings.Null)] public int? MinAge { get; set; }
    [Column("MaxAge")] [NullSetting(NullSetting = NullSettings.Null)] public int? MaxAge { get; set; }
    [Column("PromoOfTierId")] [NullSetting(NullSetting = NullSettings.Null)] [Index(IndexTypes.NonClustered)] public int? PromoOfTierId { get; set; }
    [Column("SortOrder")] [NullSetting(NullSetting = NullSettings.NotNull)] public int SortOrder { get; set; }
    [Column("LegacyCategory")] [NullSetting(NullSetting = NullSettings.Null)] public int? LegacyCategory { get; set; }
}

[TableName("SeasonPriceCategories")]
[PrimaryKey("Id", AutoIncrement = true)]
[ExplicitColumns]
public class SeasonPriceCategoryRecord
{
    [Column("Id")] [PrimaryKeyColumn(AutoIncrement = true, IdentitySeed = 1)] public int Id { get; set; }
    [Column("SeasonPriceId")] [NullSetting(NullSetting = NullSettings.NotNull)] [Index(IndexTypes.NonClustered)] public int SeasonPriceId { get; set; }
    [Column("Category")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Category { get; set; }
    [Column("TierId")] [NullSetting(NullSetting = NullSettings.Null)] [Index(IndexTypes.NonClustered)] public int? TierId { get; set; }
    [Column("SalePrice")] [NullSetting(NullSetting = NullSettings.NotNull)] public decimal SalePrice { get; set; }
    [Column("Quota")] [NullSetting(NullSetting = NullSettings.Null)] public int? Quota { get; set; }
    [Column("TicketPrice")] [NullSetting(NullSetting = NullSettings.Null)] public decimal? TicketPrice { get; set; }
    [Column("Offered")] [NullSetting(NullSetting = NullSettings.Null)] public bool? Offered { get; set; }
    [Column("TicketOffered")] [NullSetting(NullSetting = NullSettings.Null)] public bool? TicketOffered { get; set; }
    [Column("TicketQuota")] [NullSetting(NullSetting = NullSettings.Null)] public int? TicketQuota { get; set; }
    [Column("PassAvailableFrom")] [NullSetting(NullSetting = NullSettings.Null)] public DateTime? PassAvailableFrom { get; set; }
    [Column("PassAvailableUntil")] [NullSetting(NullSetting = NullSettings.Null)] public DateTime? PassAvailableUntil { get; set; }
    [Column("TicketAvailableUntil")] [NullSetting(NullSetting = NullSettings.Null)] public DateTime? TicketAvailableUntil { get; set; }
    [Column("ArticleGuid")] [NullSetting(NullSetting = NullSettings.Null)] public Guid? ArticleGuid { get; set; }
    [Column("Reserved")] [NullSetting(NullSetting = NullSettings.NotNull)] public int Reserved { get; set; }
}
