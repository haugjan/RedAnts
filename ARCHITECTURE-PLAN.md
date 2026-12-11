# Architecture plan

The living backlog. It follows the architecture audit of 2026-12-11 against main `1ec82c11` (the audit of 2026-09-08 and its eight phases are summarised at the end). Open phases come first, in the order they are worth doing; every phase is one feature branch, verified with the unit, architecture and browser tests, deployed to dev first and to prod on explicit approval. A phase is ticked off here with its merge commit and the deviations from the plan, so this file stays the single place that says what is open.

Audit verdict in one paragraph: the structure stands and is enforced (46 architecture tests, three of five baselines empty, no port with a framework type, no component or view with a port). Three things grew since September without the rules seeing them: the Host as a 680-line script, the Show module with its `Features/Admin` catch-all and its JSON document store without versioning or concurrency control, and the hall agent as a rule-free project with a hand-copied contract. Of the seven backlog items of September one was done (clean deploys); the other six are folded into the phases below.

## Phase 1: immediate fixes

Small, low-risk changes that remove the acute risks and the dead weight. Done 2026-12-11 on branch `feature/audit-phase-1`.

- [x] `ShowDatabase`: remove the process-wide `SemaphoreSlim` that serialises every Show database call and can deadlock on a nested `RunAsync`; one Umbraco scope per call is the whole protection the shared database needs.
- [x] Agent `GameSource` enum in the same order as the cloud's (the hub serialises enums as numbers, so a swissunihockey game arrived as "von Hand").
- [x] The five document repositories (`TabBoardRepository`, `RosterRepository`, `LedMediaRepository`, `AnimationTemplateRepository`, `ShowSetupRepository`) throw on an unreadable blob instead of returning `Empty`, so a parse failure can no longer be overwritten by the next save.
- [x] Dead code: `DeckFormat` with its test, `DJCommand`, the unused `InlineDateEdit`, `InlineTextEdit` and `InlineTimeEdit` components.
- [x] `.gitignore`: the generated agent copies (`wwwroot/dj/soundboard.js`, `wwwroot/show/*.css|js`) are untracked and ignored under their real path; the agent project declares them like the animation folder, so a clean build serves them.
- [x] `Features/Matchday` (one redirect) joins the renamed paths in `ShowExtensions`.
- [x] `AGENTS.md` describes the slice conventions instead of the pre-Phase-A `Ports/` folders.

## Phase 2: agent contract and rule coverage

Done 2026-12-11 on branch `feature/audit-phase-2`. Deviations: the agent joins the rules for naming only (`PayloadStore` sits in `legacy-names.txt`), not for the clock, because a local app on the hall PC reads the local clock for elapsed time and logs; `CloudLink` keeps `DateTimeOffset.Now` for the same reason. The contract test found two cloud-only fields (`Hall.AgentKey`, blanked before sending, and `Hall.Hidden`) and no agent-only field; both are listed in `contract-exceptions.txt`. The migration rule over every source file found no new destructive statement.

- [x] A contract test project (`tests/RedAnts.Show.Contract.Tests`) that references both `RedAnts.Show` and `RedAnts.Show.Agent`, compares the payload records field by field and enum by enum, and round-trips a payload through the hub's serializer into the agent's records. Candidates for a shared `RedAnts.Show.Contracts` project are listed by that test, the move itself is a later phase.
- [x] The agent assembly joins `RedAntsArchitecture.Loaded` with the naming rule.
- [x] Hygiene rules (`HygieneRules`) with the baseline `hygiene-exceptions.txt`: `async void`, blocking on a task (`Result`, `Wait`, `GetAwaiter().GetResult()` found through the call dependencies), mutable static state, `Task.Run`, `new HttpClient()` and `Console` in the web modules; `DateTime.UtcNow` joined the clock rule with `clock-exceptions.txt`. Fixed on the way: `HallTab.OnHallSwitched` (async void), `SwissUnihockeyGames.LoadAsync` (`.Result`). Baselined: the four detached Umbraco writes, the Graph token cache, the seven files that read the raw UTC clock for columns and token lifetimes.
- [x] The smell report is a ratchet: `smell-baseline.txt` (36 files above 300 lines) and `capability-sizes.txt` (ten capabilities above 25 files) may only shrink.
- [x] `OwnTypes` covers the Host assembly by assembly, so `Program.cs` is visible to the rules.
- [x] `ProjectRules` covers the test projects' references and `MigrationRules` scans every source file for destructive DDL.

## Phase 3: Show module

- [x] One document store (2026-12-11): `ShowDocuments` reads one key (`SELECT … WHERE [Key] = @0`), `show.Settings` carries a `Version` column, the five repositories load it into the aggregate (`[JsonIgnore] Version`) and save through `SaveAsync(key, json, expectedVersion)`, which keeps the previous value under `<key>:Previous` and raises `ConcurrencyException` on a lost race; the admin tabs show it as a status line (`EditorTab.Guarded`). `IDJSettings` is the Spotify settings only and lives in `Features/Spotify`. `ShowSetup` is one document `Show:Setup`; the former `Show:Titles` and `Show:Led` keys are read until the first save writes the new one.
- [x] Board upgrades (2026-12-11): `TabBoardUpgrades.All` is the ordered list, `TabBoard.Revision` the level reached, a fresh board starts at `Latest`; a board from before counts its former marker keys once (`RevisionFromMarkers`, remove after dev and prod have booted once). Deviation: the seeders log an error with the exception and let the app boot instead of aborting the start, because a hall must be able to run on match day even when a board upgrade fails; the error reaches the alerts.
- [x] One schema, one component, one JSON convention (2026-12-11): `ShowSchema`, `ShowMigrationComponent`, `ShowJson`; `DJJson` is gone and `ShowSetupRepository` reads like its four siblings.
- [x] `Features/Admin` dissolved (2026-12-11): `Features/Spotify` (nine slices, three ports, four adapters; the dialogs stay with the Musik page), the sound cleanup in `Features/Sounds`, `SaveDJProfiles` in `Features/Music`, every tab in `Features/<Capability>/Admin/`; the shell keeps `ShowAdminPage`, `ShowAdminController`, `ShowAdminPages` (the one page list for controller, navigation and the per-hall flag), `ShowAdminState`, `ShowAdminManifestReader`, `StatusLine` and `EditorTab`. The rendering switch stays in `ShowAdminPage.razor` because «Bedienung» composes three capabilities.
- [x] `AgentSync` split (2026-12-11): `AgentPayloadBuilder` composes, `IAgentPush` sends; `GameFromAgentTests` has three fakes.
- [x] Intent methods (2026-12-11): `Hall.WithDevices/Offer/UseScreen`, `TabBoard.NewButton`, `BoardButton.OfferIn/LimitedTo/OfferedEverywhere/VaryPerLeague/VaryIn`; `BoardLayout` carries the edits (`Place`, `Move`, `AddRun`, …) and `TabBoard.Check` claims the same `NumberedRun.Footprint`, so an empty run reserves its start slot in the editor and in the validation; `GameConfigFile` is in `Features/Games`, `DJSpotifyThrottled` in `Features/Spotify/Infrastructure`; the shipped vMix titles and LED templates are `ShowDefaults` in `Infrastructure/Content`, the admin reaches them through `GetDefaultShowSetup`, a new hall no longer carries copies. Deviations: no `RosterPlayer.WithSponsor` (the players tab edits rows, the roster validates the count); `Hall` keeps the `LedTemplates`/`OverlayTitles` properties for the stored halls instead of a destructive migration.
- [x] Names, part one (2026-12-11): the Show tests mirror the capabilities (`Domain/`, `Games/`, `Players/`, `Agents/`, `Spotify/`, `Sounds/`, `Music/`, `Admin/`, `Infrastructure/Content/`); `DJQueryTests`, `DJWorkflowTests` and `DJSoundCleanupTests` became `SpotifySliceTests`, `SoundSliceTests`, `MusicProfileSliceTests` and `UnusedSoundsTests`.
- [ ] Names, part two (decision 5): `Features/Setup` → `Features/Titles` + `Features/LedTemplates`, which splits the `ShowSetup` document again, and the `DJ*` prefix on the 23 soundboard classes.

## Phase 4: Host composition root

- [ ] `Program.cs` shrinks to configuration plus `AddX`/`UseX`: a `DevBadgeMiddleware` that renders the badge from the layouts instead of buffering every response, one `CookieGate` (options: name, path, title, password source, exemptions) that replaces the DJ gate, the site gate and the helper gate, and a `SitePaths` class as the only source of the six path lists, with Host tests.
- [ ] `UseStaticFiles` before the gates, so nine exemptions disappear.
- [ ] Gate hardening: `CryptographicOperations.FixedTimeEquals`, a rate limiter on the gate posts and on `/scan/{code}`, and `?key=` accepted on the gate path only (decision needed, see below).
- [ ] `UseTicketingScanAuth` becomes Admission slices (`SignInHelper`, `GetHelperSession`) with the login page as a view in `Features/Admission/Views/`; `LooksLikeBot` moves to `Features/Public/Infrastructure`.
- [ ] `TicketEvent.cshtml`: the access check as a `Check` slice, the inline CSS to `site.css`/`ticket-card.css`, the inline JS to `wwwroot/js`, the markup in partials; then `'unsafe-inline'` leaves the script source of the CSP.
- [ ] `SiteHosts` leaves the kernel for a Host-owned `SiteMap` (root domain from configuration, surfaces published by the modules); the Ticketing content-type aliases used by `WebsiteContentTypeSeeder` and `SeoController` become constants, with a rule against alias literals outside `*Aliases`.
- [ ] `TicketingApplicationBuilderExtensions` keeps three `Use…` calls; `WebsiteContentTypeSeeder` splits into types, block list, sample content and legal pages, with the legal texts as resources and a seeding failure that fails the boot.

## Phase 5: Ticketing domain

- [ ] `FlexTicketBundle` owns the bundle limit, `Rebook`, `ConvertToBoxOffice` and `AddTickets` as `CheckResult` rules; `IFlexTicketBundleRepository` shrinks to load, save and delete, and the database-only tests become unit tests.
- [ ] `ConvertibleCardResolver` becomes a domain service plus slice; `TierOfferResolver` and `ConversionOfferResolver` leave the catalog readers (backlog item 2 of September).
- [ ] `Helper` gets `Activate`, `Deactivate`, `AssignEvents` and a `HelperCode` value object; `IHelperRepository` follows the repository rule.
- [ ] `TicketNumber` replaces the eighteen copies of `ToString("N")[..8]`; `Money` reaches the ticket prices, add-ons, journal and the season pass commands; `BillingAddress.ForGuest` replaces the `FromPersistence` shortcut in `CheckoutController`.
- [ ] `GetEventFreeEntryQuotas` and `SetEventFreeEntryQuotas` move from Catalog to Admission (the only port cycle between the two); `IUnitOfWork` and `IContentCreateLinks` move to `Features/Shared` and `Features/Catalog`; `AccessGate` moves to `Domain/` with tests; `CreateSeasonPass` gets the unit of work (backlog item 4).
- [ ] `OrderFulfillment` splits into `IssueOrderedTickets`, `DeliverOrderConfirmation` and `RecordOrderSideEffects`; `IOrderRepository.TryMarkPaidAsync` becomes a conditional save of the aggregate's decision.

## Phase 6: Ticketing duplication and lists

- [ ] One card import (`Email`/`BuyerEmail` unified by an additive migration first), one card mailer, one export dialog, one import dialog and one send dialog for the four card kinds, following `TicketPrintDialog`.
- [ ] One list pattern for the four admin lists with server-side search and paging in the readers (backlog item 1 of September, the flex bundle of 1250 tickets).
- [ ] The inline dialogs of `AdminHelpersComponent` (five) and `AdminEventsComponent` (four) become components; `AdminStatsComponent` splits per report and its threshold and range rules move to the domain.
- [ ] `TicketType.DisplayName()` once in `SalesEnums`; `SeasonSingleTicket` becomes `FlexTicket` and `TicketType.SeasonSingle` becomes `TicketType.Flex` (same stored value); `Catalog` splits into `Seasons`, `Pricing` and `Shop`; `TicketingMigration.cs` splits into one file per step (backlog item 3), `TicketingContentTypeSeeder` by content type.
- [ ] Inline `<style>` blocks of the scanner and admin components move to `wwwroot/css`.

## Phase 7: documentation

- [ ] `ARCHITECTURE.md`: the "Design rationale and gotchas" section splits into the hardware notes (`HALLENSTEUERUNG.md`, agent README), the deployment notes (`deploy/README.md`) and a dated `DECISIONS.md`; numbers leave the prose (the test output carries them); the status section states the verdict and points here.
- [ ] `README.md` opens with a reading path (the business, the four surfaces, running locally, the architecture sections, the tests as the rules, this backlog); `CLAUDE.md` lists the real folders (no `scripts/`, no `uSync/` in the checkout) and the thirteen Show capabilities; `COORDINATION.md` is archived or deleted (decision needed).

## Decisions needed

1. `?key=<password>` on every URL (convenient for sharing test links, but the password lands in logs) or only on the gate page.
2. `COORDINATION.md`: delete or move to a history folder.
3. String enums on the hub: safer for the contract, but every running agent must be on the new release before the cloud sends strings; until then the enum order is aligned and the contract test guards it.
4. The renames `SeasonSingleTicket → FlexTicket` and `Catalog → Seasons/Pricing/Shop` touch about 170 files; worth it only if the team reads the code more often than it ships it.
5. The remaining Show renames: `Features/Setup` into `Features/Titles` and `Features/LedTemplates` (two documents again, two admin tabs that already exist) and the `DJ*` prefix on the 23 soundboard classes (`DJProfile`, `DJButton`, `DJSound` are the JSON shape the board and the Companion module read, so only the class names change, never the property names).

## Done: the autumn plan of 2026 (phases A to H, all live since 2026-09-10)

- **A, feature folders:** one module per class library, capability folders with slices, ports, admin UI, views and adapters, namespaces follow the folders, `FeatureViewLocationExpander`, the folder rules now in `CLAUDE.md` (commits `d77c31e`, `e2b2fae`, `db14a68`).
- **B, command and read models:** `I<Aggregate>Repository` with load, save and delete only, one `I…Reader` per screen with immutable read models, handlers as the only entry for components, controllers and views, enforced by `UiRules` and `PortRules` (commits `5c4bdf1`, `b553e87`, `ae6fbfd`, `69658c5`).
- **C, one component per dialog:** 37 dialog components, the list components fell to 400 to 520 lines (commits `93c5d7e`, `bc54d76`, `e799a37` and their siblings).
- **D, unit of work:** `IUnitOfWork` on Umbraco's core scope around `PlaceOrder`, `OrderFulfillment`, `CreateAdminOrder`, `RefundOrder` and the four imports; Payrexx calls and the capacity counters stay outside (commits `84b8bb9`, `7cc31e5`, `134fc7a`, `cfd591e`).
- **E, check slices:** `CanCheckout`, `CanRefund`, `CanConvert` on the blocker methods of `Cart` and `Order` (commits `f0e5dd8`, `0e80ab2`, `0c02955`, `5f23dfc`).
- **F, value objects:** `Money` and `EmailAddress` on the order, cart, pricing, refund, helper, newsletter and card addresses (commits `eea68ef`, `c75628d`, `1387024`, `da5c4fa`, `94a61a6`).
- **G, testability:** `TimeProvider` in the factories and jobs, the agent database fixture with `[DatabaseFact]`, the PDF test path from the assembly (commits `e1f9e8e`, `4b1f0a9`, `96e7ffa`).
- **H, fail fast migration:** `MigrationStateCheck` names the database and the foreign state, the deploy summary shows the log tail (commit `d3adb0f`).

The detailed target trees, steps and deviation notes of those phases are in the git history of this file before 2026-12-11.
