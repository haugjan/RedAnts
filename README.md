# RedAnts

Public website, self-service ticketing and hall control for Red Ants Rychenberg Winterthur, built on **Umbraco CMS 17 / .NET 10**.

## Repository layout

| Folder | Application |
|---|---|
| `RedAnts-WebApp/` | Everything that runs on .NET: the web app, the hall agent, the simulator, the tests (`src/`, `tests/`, `RedAnts.slnx`, `docs/`, `deploy/`, `scripts/`). Changes here (and to `.github/workflows/deploy.yml`) deploy the web app; the agent and the simulator have their own release workflows. |
| `RedAnts-Halle-Companion/` | Bitfocus Companion module (Node/yarn, npm package `companion-module-redants-halle`) that drives a hall agent's deck through its `/deck` endpoints. Released by `.github/workflows/halle-companion-release.yml` under the tag `halle-companion-v<version>`. |

## Applications

Four things run, three of them in the hall:

| Application | Runs where | What it does |
|---|---|---|
| **Web app** (`RedAnts.Host` + `RedAnts.Ticketing` + `RedAnts.Show`) | Azure App Service `app-redants-prod` / `-dev` | Public website, ticket shop, admission scanning, Umbraco backoffice, and the Show section: halls, music, decks, vMix titles and LED templates, the cloud board at `/bord` and the hub `/hubs/halle` the agents hang on. |
| **Hall agent** (`RedAnts.Show.Agent`) | Streaming notebook in the hall | Reads the hall clock (iCast over UDP, Bodet ScorePad over TCP), drives vMix and the sedna LED wall, serves the 32-key deck for Companion plus its own board (`/bord`), match clock (`/uhr`) and game mask (`/spiel`) on port 5150, and reports score, clock and state back to the cloud. Installation: `RedAnts-WebApp/src/RedAnts.Show.Agent/README.md`. |
| **Companion module** (`RedAnts-Halle-Companion`) | Bitfocus Companion on the same notebook | Turns a physical Streamdeck into the deck: one instance per deck, one preset per key number. It knows nothing but numbers, the configuration decides what a key shows and does. |
| **Simulator** (`RedAnts.Show.Simulator`) | Any dev machine | Stands in for match clock, vMix and LED wall so the agent can be tested without a hall. |

A hall without a notebook needs none of this: halls that only play music are opened as a browser board on `show.redants.ch/bord`. What the hall control does and why is written down in `HALLENSTEUERUNG.md`.

All commands below are meant to be run from the repository root.

## Environments

Each surface has its own custom domain, routed by host in `Program.cs`:

| Surface | Production | Dev |
|---|---|---|
| Public / tickets | `tickets.redants.ch` | `tickets-dev.redants.ch` |
| Scanning | `scan.redants.ch` | `scan-dev.redants.ch` |
| Admin / backoffice | `admin.redants.ch` | `admin-dev.redants.ch` |
| Board / soundboard (Show) | `show.redants.ch` | `show-dev.redants.ch` |

App Services `app-redants-prod` / `app-redants-dev` (Switzerland North). Prod runs on a Premium plan and every deployment goes through its `staging` slot, so a release swaps in without an HTTP interruption. Only `tickets.redants.ch` is search-indexed; all other hosts (every `*-dev`, the scan/admin subdomains, `*.azurewebsites.net`) send `noindex`. Payrexx: prod uses the live `redants` instance, dev the `redants-test` instance.

## Requirements

- .NET 10 SDK
- Access to the shared **Azure SQL dev database**. There is no local database file: a local run connects to Azure SQL with your Entra identity (`Authentication=Active Directory Default`, taken from `az login`), so no password is stored anywhere. SQLite has been removed entirely.

The connection string carries no secret and can be set once as a user secret (or come from Key Vault, see `appsettings.Development.json`):

```bash
dotnet user-secrets set "ConnectionStrings:umbracoDbDSN" "Server=tcp:sql-redants-ch.database.windows.net,1433;Database=sqldb-redants-dev;Authentication=Active Directory Default;Encrypt=True;" --project RedAnts-WebApp/src/RedAnts.Host
dotnet user-secrets set "ConnectionStrings:umbracoDbDSN_ProviderName" "Microsoft.Data.SqlClient" --project RedAnts-WebApp/src/RedAnts.Host
```

The `Agent` launch profile (`--launch-profile Agent`, port 5606) targets the `sqldb-redants-agent` copy instead and uses the classic backoffice login; see the "Agent test track" section in `CLAUDE.md`.

## Run locally

```bash
dotnet run --project RedAnts-WebApp/src/RedAnts.Host
```

- Serves on the ports in `RedAnts-WebApp/src/RedAnts.Host/Properties/launchSettings.json`; backoffice at `/umbraco`.
- The Umbraco schema and an admin account already live in the shared dev database, so there is no installer step. Content types and sample content are (re)seeded in code on every boot, idempotently.
- Local development runs with test Turnstile keys and empty Payrexx credentials, so captcha and payment are effectively stubbed until real secrets are supplied via user secrets.
- A soft **site access gate** (HTTP Basic, `BasicAuth:Password`) fronts the public site in every environment. To browse locally without it, start with an empty password (`BasicAuth__Password=`) or unlock via `/__gate` (or append `?key=<password>` to any URL).

## Backoffice login (Microsoft / Entra ID)

The Umbraco backoffice (`admin[-dev].redants.ch` → `/umbraco`) signs in through **Microsoft Entra ID** for `@redants.ch` accounts. Local password login is disabled (`DenyLocalLogin`), and only **existing** Umbraco users are linked by e-mail (no auto-provisioning of new users). Config keys (empty in `appsettings.json`, supplied per environment):

```bash
dotnet user-secrets set "BackOfficeAuth:TenantId" "<tenant id>"
dotnet user-secrets set "BackOfficeAuth:ClientId" "<app registration client id>"
dotnet user-secrets set "BackOfficeAuth:ClientSecret" "<client secret>"
```

For DEV/PROD the same keys come from App Service app settings (`BackOfficeAuth__TenantId` / `__ClientId` / `__ClientSecret`). The provider only activates when all three are set: leave them empty (e.g. a fresh local run) and the classic Umbraco login stays active, which doubles as the **break-glass** access. The Entra app registration (single tenant, redirect URIs `/umbraco-entra-signin` for each admin host plus `http://localhost:5601/...`) is created with `RedAnts-WebApp/docs/backoffice-entra-appreg.ps1`. Existing backoffice users must have their `@redants.ch` address set as their Umbraco user e-mail, otherwise linking fails.

## Project layout

The solution `RedAnts-WebApp/RedAnts.slnx` is split per slice (details in `ARCHITECTURE.md`):

| Path | Purpose |
|------|---------|
| `RedAnts-WebApp/src/RedAnts.Host/` | Web app (`AssemblyName=RedAnts`): `Program.cs`, Umbraco, `Infrastructure/Shared`, Website slice, Umbraco template views, shared `wwwroot/`, `uSync/`. |
| `RedAnts-WebApp/src/RedAnts.Ticketing/` | Razor class library: the whole ticketing slice cut into capability folders (`Domain/`, `Features/<Capability>/` with slices, ports, `Admin/`, `Views/` and `Infrastructure/` adapters, top-level `Infrastructure/` for boot and migrations), compiled views, assets under `/_content/RedAnts.Ticketing/`. |
| `RedAnts-WebApp/src/RedAnts.Show/` | Razor class library: hall control and soundboard (`/bord`, the admin pages under `/admin/show`, the hub `/hubs/halle`, the sounds under `/dj/sound`, SQL schema `show`) with the capabilities `Features/Halls`, `Games`, `Agents`, `Board`, `Matchday`, `Music`, `Sounds`, `Setup` and `Admin`. |
| `RedAnts-WebApp/src/RedAnts.Show.Agent/` | The hall agent: a local .NET service that reads the hall clock, drives vMix and the LED wall and serves the deck, the board and the match clock in the hall. |
| `RedAnts-WebApp/src/RedAnts.Show.Simulator/` | Local stand-in for match clock, vMix and LED wall. |
| `RedAnts-WebApp/tests/` | One xunit project per slice (`RedAnts.Kernel.Tests`, `RedAnts.Host.Tests`, `RedAnts.Ticketing.Tests`, `RedAnts.Show.Tests`, `RedAnts.Show.Agent.Tests`) plus `RedAnts.Architecture.Tests` and `RedAnts.BrowserTests` (Playwright, skipped unless `E2E_BASE_URL` is set). |

Each module layers internally as `Domain/` → `Features/<Capability>/` (slices and ports at the root, `Admin/` UI, `Views/`, `Infrastructure/` adapters) → top-level `Infrastructure/` (boot, migrations, content seeding). MVC views are resolved per capability by `FeatureViewLocationExpander`.

## Data model (ticketing)

Catalog entities (Season, Venue, Event) are **Umbraco Document Types**, not database tables. Sales, admissions, pricing, add-ons, the email outbox and the session cache live in NPoco tables, created by `CreateTicketingSchema` plus a chain of additive migrations in `RedAnts-WebApp/src/RedAnts.Ticketing/Infrastructure/TicketingMigration.cs`. Every step is idempotent: each table is created only when missing (`EnsureTable`/`TableExists`) and each new column is gated by `ColumnExists`, so a new table or column appears without a database drop. Umbraco records the reached plan state and skips the plan when nothing changed; `Migrations:ForceToken` replays it once per new token value. In Azure the plan runs as a pipeline step (`dotnet RedAnts.dll --migrate`) with the deploy identity, which is the only one holding DDL rights; locally it runs at boot (`Migrations:RunAtBoot`).

Conventions:

- **Enums are stored as their integer value** (not `nvarchar`): `Category` (`TicketCategory`, or `MemberCategory` on `MembershipCards`), `Status`, `PaymentMethod`, the order's `PaymentSource` and `BillingType` (`BuyerType`), `TicketType`, `FreeEntryType`, the visit-log `Type`, `OrderItemKind`, `AddOnScope` and the outbox `Status` (`EmailStatus`) are all `int` columns.
- **No enforced foreign-key constraints** (loose coupling; relationships below are logical). `EventId` / `SeasonId` hold the **Umbraco content node id** of the event/season.
- A ticket's admission is one `TicketEventVisits` row per `(event, ticket)`; the individual in/out scans are appended to `TicketEventVisitsLogs`. `TicketEventVisits.TicketUuid` is a polymorphic link to the `Uuid` of the ticket named by `TicketType` (null for a `FreeEntry` visit, whose kind is in `TicketEventFreeEntries`). A partner club's own ticket is a `FreeEntry` of type `PartnerClub` and carries the SHA-256 hash of its scanned code in `TicketEventFreeEntries.PartnerCode`, which is what refuses its second use; `TicketEventFreeEntryQuotas.PartnerCodes` decides per event whether such foreign codes are accepted at all.

```mermaid
erDiagram
    Event_node  ||--o| EventPrices : "has 0..1"
    Season_node ||--o| SeasonPrices : "has 0..1"
    Season_node ||--o{ SeasonPriceTiers : "SeasonId"
    Season_node ||--o{ SeasonAddOns : "SeasonId"
    EventPrices  ||--o{ EventPriceCategories : "n category rows"
    SeasonPrices ||--o{ SeasonPriceCategories : "n category rows"
    SeasonPriceTiers |o--o{ EventPriceCategories : "TierId"
    SeasonPriceTiers |o--o{ SeasonPriceCategories : "TierId"

    Orders |o--o{ EventTickets : "OrderId"
    Orders |o--o{ SeasonSingleTickets : "OrderId"
    Orders |o--o{ SeasonPasses : "OrderId"
    Orders |o--o{ MembershipCards : "OrderId"
    Orders ||--o{ OrderItems : "OrderId (financial line items)"
    Orders ||--o{ OrderAddOns : "OrderId (add-on lines)"
    Orders ||--o{ OrderStatusLogs : "OrderId (status history)"

    Event_node  ||--o{ EventTickets : "EventId"
    Season_node ||--o{ SeasonSingleTickets : "SeasonId"
    Season_node ||--o{ SeasonPasses : "SeasonId"
    Season_node ||--o{ MembershipCards : "SeasonId"
    Event_node  ||--o{ TicketEventVisits : "EventId"
    Event_node  ||--o| TicketEventFreeEntryQuotas : "EventId (0..1)"

    Event_node  ||--o{ EventTicketBundles : "EventId"
    Season_node ||--o{ FlexTicketBundles : "SeasonId"
    EventTicketBundles |o--o{ EventTickets : "BundleId"
    FlexTicketBundles  |o--o{ SeasonSingleTickets : "BundleId"

    TicketEventVisits ||--o{ TicketEventVisitsLogs : "VisitId"
    TicketEventVisits ||--o| TicketEventFreeEntries : "VisitId (FreeEntry only)"

    Event_node {
        int Id PK "Umbraco content node"
    }
    Season_node {
        int Id PK "Umbraco content node"
    }

    Orders {
        int Id PK
        string OrderNumber UK
        string BillingFirstName
        string BillingLastName
        string BillingStreet
        string BillingAddressLine2 "null"
        string BillingPostalCode
        string BillingCity
        string BillingCountry
        string BillingEmail
        string BillingPhone "null"
        int BillingType "null; enum BuyerType"
        string BillingCompany "null"
        string Currency
        decimal SubtotalNet
        decimal VatRate
        decimal VatAmount
        decimal TotalGross
        string SellerUid "null"
        int PaymentMethod "enum PaymentMethod"
        int PaymentSource "null; enum PaymentSource"
        int Status "enum OrderStatus"
        string PayrexxGatewayId "null; Payrexx gateway id"
        string FulfillmentPayload "null; JSON snapshot for the webhook"
        datetimeoffset CreatedAt
        datetimeoffset PaidAt "null"
    }

    EventTickets {
        int Id PK
        string Uuid UK
        int EventId "Umbraco event node"
        int Category "enum TicketCategory"
        int TierId "null; SeasonPriceTiers"
        decimal Price
        int OrderId FK "null"
        int BundleId FK "null; EventTicketBundles"
        int Status "enum TicketStatus"
        datetimeoffset CreatedAt
        bool Redeemed
        int BuyerType "null; enum BuyerType"
        string CreatedByName "null; admin creator"
    }

    SeasonSingleTickets {
        int Id PK
        string Uuid UK
        int SeasonId "Umbraco season node"
        int Category "enum TicketCategory"
        int TierId "null; SeasonPriceTiers"
        decimal Price
        int OrderId FK "null"
        int BundleId FK "null; FlexTicketBundles"
        int Status "enum TicketStatus"
        datetimeoffset CreatedAt
        int RedeemedEventId "null; the event it was consumed at"
        bool Redeemed
    }

    SeasonPasses {
        int Id PK
        string Uuid UK
        int SeasonId "Umbraco season node"
        int Category "enum TicketCategory"
        int TierId "null; SeasonPriceTiers"
        decimal Price
        int OrderId FK "null"
        int Status "enum TicketStatus"
        datetimeoffset CreatedAt
        string Reference "null"
        string BuyerEmail "null"
        int BuyerType "null; enum BuyerType"
    }

    MembershipCards {
        int Id PK
        string Uuid UK
        int SeasonId "Umbraco season node"
        int Category "enum MemberCategory"
        int OrderId FK "null"
        int Status "enum TicketStatus"
        datetimeoffset CreatedAt
        string FirstName "null"
        string LastName "null"
        datetime Birthday "null"
        string Email "null"
        string Reference "null"
    }

    TicketEventVisits {
        long Id PK
        int EventId "Umbraco event node"
        int TicketType "enum TicketType"
        string TicketUuid "null for FreeEntry; else ticket Uuid"
        bool IsInside "current presence"
        datetimeoffset CreatedAt
    }

    TicketEventVisitsLogs {
        long Id PK
        long VisitId FK
        int Type "enum VisitLogType (CheckIn/CheckOut)"
        datetimeoffset OccurredAt
        string ScannedBy "null"
    }

    TicketEventFreeEntries {
        long Id PK
        long VisitId FK "unique; one per FreeEntry visit"
        int FreeEntryType "enum FreeEntryType"
        string PartnerCode "null; SHA-256 of a partner club's scanned ticket code"
    }

    EventPrices {
        int Id PK
        int EventId UK "Umbraco event node"
        int TotalSalesQuota "null; Verkaufskontingent gesamt"
        int AdmissionQuota "null; Einlasskontingent (persons)"
    }

    EventPriceCategories {
        int Id PK
        int EventPriceId FK
        int Category "enum TicketCategory"
        int TierId "null; SeasonPriceTiers"
        decimal SalePrice
        int Quota "null; Kontingent per category"
        datetime AvailableUntil "null; sale deadline"
        guid ArticleGuid "null; stable article id"
        int PartnerEventId "null; combo ticket: second event node"
        decimal PartnerPrice "null; share of SalePrice booked on the partner ticket"
    }

    SeasonPrices {
        int Id PK
        int SeasonId UK "Umbraco season node"
        int TotalSalesQuota "null"
        int DefaultTicketSalesQuota "null; default for new events"
    }

    SeasonPriceTiers {
        int Id PK
        int SeasonId "Umbraco season node"
        string Name
        int MaxAge "null"
        int PromoOfTierId "null; makes this the promo of a base tier"
        int SortOrder
        int LegacyCategory "null"
    }

    SeasonPriceCategories {
        int Id PK
        int SeasonPriceId FK
        int Category "enum TicketCategory"
        int TierId "null; SeasonPriceTiers"
        decimal SalePrice "pass price"
        int Quota "null"
        decimal TicketPrice "null; season single-ticket price"
        bool Offered "null; pass offered"
        bool TicketOffered "null; single ticket offered"
        int TicketQuota "null"
        datetime PassAvailableFrom "null; pass sale start"
        datetime PassAvailableUntil "null"
        datetime TicketAvailableUntil "null"
        guid ArticleGuid "null"
    }

    SeasonAddOns {
        int Id PK
        int SeasonId "Umbraco season node"
        string Label
        string LongTitle "null; public promo title"
        decimal Price
        bool Active
        int SortOrder
        int Scope "enum AddOnScope (PerPass/PerOrder)"
        string AllowedTierIds "null; CSV of tier ids, empty = all"
        bool PromoOnly "only offered on a promo tier"
        bool RequireMobileNumber "forces mobile number at checkout"
        string InfoBeforePurchase "null; tooltip"
        string InfoAfterPurchase "null; confirmation + mail"
        guid ArticleGuid "null"
    }

    OrderItems {
        int Id PK
        int OrderId FK
        int Kind "enum OrderItemKind"
        guid ArticleGuid "null"
        int RefId "event or season node id"
        int Category "enum TicketCategory"
        string Label
        int Quantity
        decimal UnitPrice
    }

    OrderAddOns {
        int Id PK
        int OrderId FK
        int SeasonId
        string Label
        decimal Price
        int Quantity
        bool Delivered
    }

    OrderStatusLogs {
        long Id PK
        int OrderId FK
        int ToStatus "enum OrderStatus"
        string ChangedBy "null"
        datetimeoffset OccurredAt
        string Note "null"
    }

    EventTicketBundles {
        int Id PK
        int EventId "Umbraco event node"
        int Category "enum TicketCategory"
        string Reference
        datetimeoffset CreatedAt
    }

    FlexTicketBundles {
        int Id PK
        int SeasonId "Umbraco season node"
        int Category "enum TicketCategory"
        string Reference
        datetimeoffset CreatedAt
    }

    TicketEventFreeEntryQuotas {
        int Id PK
        int EventId "Umbraco event node"
        int SuQuota "null; +Player/Staff/Official/Child/Helper/Partner quotas"
        int SuFixed "null; +Player/Staff/Official/Child/Helper/Partner fixed pre-counts"
        bool PartnerCodes "foreign partner club QR codes allowed at this event"
    }

    NewsletterSignups {
        int Id PK
        string Email
        string Name "null"
        string Source
        datetimeoffset SignedUpAt
        int Status "enum NewsletterTransferStatus"
        datetimeoffset TransferredAt "null"
    }
```

Enum integer values (order defines the stored number):

| Enum | Values |
|------|--------|
| `TicketCategory` | 0 Adult, 1 AdultPromo, 2 Youth, 3 YouthPromo, 4 Child |
| `MemberCategory` (on `MembershipCards`) | 0 RedAnts, 1 Block4 |
| `TicketType` | 0 EventTicket, 1 SeasonSingle, 2 SeasonPass, 3 MemberCard, 4 FreeEntry |
| `FreeEntryType` | 0 Player, 1 Staff, 2 Official, 3 SwissUnihockeyFreeCard (Graue Swiss UH Card), 4 Child, 5 Helper, 6 PartnerClub (Partnerverein HCR/WinU) |
| `OrderStatus` | 0 Draft, 1 Paid, 2 Cancelled, 3 Refunded |
| `TicketStatus` | 0 Valid, 1 Cancelled, 2 Blocked |
| `PaymentMethod` | 0 Payrexx, 1 Cash, 2 Twint, 3 Invoice, 4 Manual |
| `PaymentSource` | 0 Sponsoring, 1 Marketing, 2 Goodwill, 3 Online, 4 Cash, 5 TwintCode, 6 Terminal, 7 Invoice |
| `BuyerType` (order `BillingType`, ticket `BuyerType`) | 0 Private, 1 Company |
| `OrderItemKind` | 0 EventTicket, 1 SeasonSingle, 2 SeasonPass, 3 MemberCard, 4 AddOn |
| `AddOnScope` | 0 PerPass, 1 PerOrder |
| `VisitLogType` | 0 CheckIn, 1 CheckOut |
| `NewsletterTransferStatus` | 0 Pending, 1 Transferred |

`TicketCategory` is retained on issued rows for labelling, but **live pricing is keyed by per-season price tiers** (`SeasonPriceTiers`), not the fixed category: a tier carries a `Name`, optional `MaxAge`, and an optional `PromoOfTierId` that makes it the Sonderaktion variant of a base tier. `EventPriceCategories`/`SeasonPriceCategories` and the issued tickets/passes therefore carry a nullable `TierId`.

Availability for sale is resolved by `EventPricingReader`: a category is sold out once its own `Quota`, or the event's `TotalSalesQuota`, is reached by the valid `EventTickets` already issued. `AdmissionQuota` caps the number of admitted persons (tickets plus free entries).

A **combo ticket** is a price row with a `PartnerEventId`: buying it issues one `EventTickets` row per event, so admission, PDF/QR delivery and the per-event statistics stay untouched. `SalePrice` is what the buyer pays for both games, `PartnerPrice` the share booked on the partner event's ticket (0 keeps the whole revenue on the event that offers the combo). The partner event must offer the same tier; both quotas are reserved. The combo is configured on one of the two events only, yet it is advertised and sold on both event pages and teased in the event list on the ticketing home.

## Documentation

- `ARCHITECTURE.md`: design, layering, content-slice model, the ticketing data model, code-first seeding, and the runtime-compiled Razor caveats.
- `HALLENSTEUERUNG.md`: what the hall control does, the deck model and the open points (German).
- `RedAnts-WebApp/src/RedAnts.Show.Agent/README.md`: installing the hall agent, its ports, the key commands and the clock telegrams.
- `RedAnts-Halle-Companion/README.md`: setting the Companion module up for a Streamdeck.
- `CLAUDE.md` / `AGENTS.md`: working conventions for AI coding agents.

## Tech stack

Umbraco 17, .NET 10, **Azure SQL** (`Microsoft.Data.SqlClient`), uSync, Sqids (opaque URL ids), Payrexx (payment), Microsoft Graph (transactional email, drained from a SQL outbox), QuestPDF (PDF tickets), Cloudflare Turnstile (captcha), Azure Blob Storage (media in prod). Default culture is Swiss German (`de-CH`).
