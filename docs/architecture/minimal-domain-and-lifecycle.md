# DarkVessels — Minimal Domain, Lifecycle, and Provider Design

**Status:** Approved direction at Gate A on 2 November 2026; implementation remains incremental\
**Tasks:** `ARC-02`, `ARC-03`, `ARC-04`\
**Purpose:** Define the smallest stable vocabulary and boundaries needed to write honest C# tests without copying the historical startup architecture.

**Related documents:** [product specification](../../specs/active/specs.md) · [acceptance-test catalogue](../../specs/verification/acceptance-catalogue.md) · [fixture contract](../../specs/verification/fixture-contract.md)

## Design constraints

- One modular monolith, one PostgreSQL/PostGIS database, and one durable worker job type.
- Business rules must be testable without EF Core, HTTP, system time, filesystem paths, credentials, or a public network.
- Every customer-facing record carries organisation ownership; resource checks happen on the server.
- An explicit `no_data` terminal outcome is not an error.
- The bounded retry policy and temporary-file retention are delivered P1 reliability seams. Retention has an injected 24-hour maximum age and hourly sweep, but applies only to private exact staging files; final opaque previews remain retained. Neither seam widens live customer composition or scientific-detection scope.

## Small P0 model

```text
Organisation
└─ AppUser / membership
   ├─ Buyer
   ├─ Maritime analyst
   └─ Platform operator

DataSelection ──< DataOffer
     │                 │
     └──── PurchaseOrder ─── Investigation ─── InvestigationResult
               └──────────── OperationalReview
                                      └──── InvestigationEvent
```

| Type | Essential P0 responsibility |
| --- | --- |
| `Organisation` | Tenant boundary for customer-facing records. |
| `AppUser` / membership | Identity, organisation, and one P0 role. |
| `DataSelection` | Owned AOI, inclusive date range, requested collection set, and canonical active source-policy mode snapshot. The current bounded snapshot permits only `fixture`; a future controlled live slice must explicitly widen it. |
| `DataOffer` | Bounded discovered offer: source mode/ID, collection, acquisition time, spatial context, optional catalogue thumbnail. |
| `PurchaseOrder` | Simulated quote, selected-offer snapshot, owner/organisation, checkout idempotency key, and one investigation. |
| `Investigation` | Durable job: state, correlation ID, timestamps, safe status, effective run parameters, terminal outcome, and a normalised failure category only when failed. |
| `InvestigationResult` | Provenance, safe preview reference, elapsed timing, and safe processing summary. Exact fixture results require a fixture marker-set ID; exact live results require it to be `null` and use the fixed non-detection summary. |
| `InvestigationEvent` | Safe correlated operational event; never raw credentials, raw provider payloads, or arbitrary exception text. |
| `OperationalReview` | One immutable same-organisation maritime-analyst usability check for a terminal order. It records reviewer, UTC timestamp, and `Usable`/`RequiresFollowUp` separately from the acquisition result; it is never a scientific or vessel-detection conclusion. |
| `PreviewTemporaryFileCleanupAudit` | Path-free operational record of one private staging-file retention sweep: UTC time, cutoff, aggregate eligible/deleted/failed counts, and fixed completed/failed outcome. It has no foreign key to an investigation and therefore cannot change a successful result. |

### Value objects and boundaries

| Value object / boundary | Rule |
| --- | --- |
| `DateRange` | User-facing `DateOnly` start/end are inclusive; validates ordering and configured inclusive duration. Provider conversion occurs outside the domain. |
| `Wgs84PolygonInput` | Typed single WGS84 exterior-ring input with structural checks only: required input, finite/in-range coordinates, exact closure, and sufficient distinct vertices. It is not a fully validated AOI. |
| `GeoJsonPolygonInputParser` | Web-boundary translator for exactly one bare GeoJSON `Polygon` geometry with one two-dimensional exterior ring. It rejects malformed input, non-numeric coordinates, holes, and unsupported shapes before delegating structural checks to `Wgs84PolygonInput`; JSON remains outside Domain/Infrastructure. |
| `SelectionDraftValidator` | Web-boundary composition of the GeoJSON parser, strict unambiguous date parsing, `DateRange`, and `RequestedCollections`. It returns safe field/code errors and no valid draft when any constituent rule fails; it neither persists nor searches. |
| `New-selection form` | An authorised, antiforgery-protected Web form binds and validates a draft, then sends only typed domain values plus trusted identity to the creation boundary. A successful creation redirects to the selection review route; ordinary Web tests replace the durable-write port with a recording double. |
| `Leaflet AOI map` | A small Leaflet 1.9.4 client-side map centred on Denmark lets a pointer user click vertices, undo the latest vertex, or clear and redraw. At three vertices it serializes one closed bare GeoJSON `Polygon` geometry into the draft field. The labelled GeoJSON textarea remains visible as a keyboard-operable alternative and the server still validates either input path. OpenStreetMap is only a visual base-map provider; it is not Copernicus/satellite acquisition data, and production tile-provider policy remains later deployment work. |
| `Selection review map` | A separate read-only Leaflet map renders only after the existing visible-selection lookup succeeds. A Web serializer emits one numeric, closed, WGS84 exterior-ring GeoJSON Polygon in a `data-*` attribute; unexpected stored geometry yields a safe unavailable message rather than raw data or an exception. Its static status text explains the no-JavaScript fallback, and the local script independently rejects out-of-range or degenerate rings before Leaflet renders. It has no selection-ID API, edit handler, or provider call. |
| `AoiAreaLimit` | Typed positive finite maximum in square kilometres, bound at the composition root from `RequestBounds:MaxAoiAreaKm2`. |
| `PostGisAoiValidator` | Infrastructure boundary that uses parameterized WKT, `ST_IsValid`, and WGS84 `geography` area before a durable selection write. It returns only safe field/error codes. |
| `SourcePolicySnapshot` | Composition-root policy that canonicalises the active source mode before it reaches a selection. The current type accepts `fixture` with live disabled only and fails startup for a live/unknown configuration. |
| `DataSelectionCreationService` | Infrastructure-owned durable-write boundary. It calls the spatial validator before creating an SRID-4326 polygon, derives owner/organisation only from `RequestingUser`, and stores the injected source-policy snapshot. A fresh local PostGIS HTTP run proves valid trusted creation/redirect plus safe no-write responses for self-intersecting and over-area inputs; it is not browser-execution evidence. |
| `IDataSelectionReadService` | Narrow read boundary used by the review route. Its production implementation applies the persisted ownership filter; an ordinary Web test double makes the authorised page/map contract independently testable without replacing that production filter. |
| `DataSelectionVisibility` | Internal shared Infrastructure predicate for buyer-own and same-organisation-analyst selection visibility. Read and checkout boundaries use the same trusted `RequestingUser` rules rather than a browser-supplied owner/organisation. |
| `FixtureOfferProvider` | Pure Domain component that holds trusted fixture-offer metadata—safe spatial context, explicit simulated quote, and opaque fixture outcome ID—as a bounded, acquisition-time/offer-ID ordered, read-only set per **fixture case**. Its key is explicitly not a persisted selection ID. Infrastructure must establish a semantic fixture-case match before calling it. |
| `IDataSelectionOfferDiscoveryService` / `FixtureOfferCatalog` / `FixtureDemonstrationOfferDiscoveryService` | The embedded v1 catalogue remains an exact semantic matcher for trusted named cases and distinguishes its explicit no-offer case from an exact miss. The fixture-only demonstration wrapper preserves every exact result, then validates an unmatched persisted selection against source/date/collection/WGS84 policies and creates one stable selection-bound option per collection. Acquisition time and bbox derive from trusted persisted values; quote/source metadata and opaque `outcome-no-data` are server-controlled. Invalid/live inputs remain empty, and neither layer uses a network client or browser-supplied price/outcome/fixture-case key. Checkout rediscovers through the same wrapper after visible-selection lookup. |
| `RequestedCollections` | One or both configured supported collection IDs (`sentinel-1` and/or `sentinel-2` in fixture v1). It validates required, supported, non-duplicate input; stores values in canonical configured order; and is independent of caller mutation. The current persistence entity maps the set to required PostgreSQL `text[]`. A selected offer and purchase-order offer snapshot still have exactly one collection. |
| `RequestBounds` | Configuration-derived area, date, offer-count, and preview limits; tests name settings rather than copy magic values. |
| `CheckoutConfirmation` | Server-generated GUID bound to one selection and one offer; it contains no browser-supplied requester, pricing, outcome, or fixture-case data. |
| `SelectedOfferSnapshot` / `RunParametersSnapshot` | Immutable copies retained on order/investigation for reproducible provenance. The checkout snapshot captures source mode, offer/context metadata, and the current display quote. Exact `fixture` requires an opaque fixture outcome ID; exact `live` requires that field to be `null`, and unknown/mixed source shapes are rejected. |
| `SimulatedQuote` | Validated display-only uppercase currency, positive amount, and explicit simulated/no-payment label; never triggers a payment provider. |
| `ICheckoutConfirmationService` / `CheckoutConfirmationService` | Fixture-only Infrastructure confirmation boundary. It returns only a generic unavailable result or order ID, rechecks the visible persisted selection and exact currently discovered offer, derives order ownership from trusted identity, and writes the aggregate in one transaction. A unique confirmation ID supports sequential replay and a unique-conflict reload path; it has no payment or provider call. |
| `PreviewReference` | Opaque reference such as `fixture://...` or a safe app-managed storage key, never a local path exposed to a user. |
| `SafeFailure` | Normalised category and safe message code, never raw exception text. |
| `TimeProvider` and ID boundary | Deterministic time and identifiers in unit tests; system services only at the composition boundary. |

## Ownership and resource rules

Every customer-facing record stores `OrganisationId` and `OwnerUserId`. Result access derives from its order/investigation rather than inventing an unrelated visibility rule.

| Role | P0 permitted scope |
| --- | --- |
| Buyer | Create selections; view only own selections, offers, orders, investigations, and results. |
| Maritime analyst | Create selections and view all customer-facing records in the same organisation. |
| Platform operator | View cross-organisation **redacted operational records and health only**; no default access to customer AOIs, imagery, or full result details. |

The final operator boundary was approved at Gate A. The conservative default prevents a platform role from becoming an untested back door into customer data, while later access tests must prove the implementation honours it.

## P0 lifecycle

```text
Queued → Acquiring → Processing → Succeeded
                    ├──────────→ NoData
                    └──────────→ Failed
```

| From | To | Trigger | Required persisted information |
| --- | --- | --- | --- |
| `Queued` | `Acquiring` | Worker atomically claims an eligible job. | Correlation ID, claimed/start timestamp, safe message, source mode. |
| `Acquiring` | `Processing` | Provider returns an acquisition payload that needs result processing/storage. | Provider duration and selected-offer/provenance context. |
| `Acquiring` | `NoData` | Valid provider search/acquisition has no eligible result. | Terminal timestamp, safe no-data code. |
| `Acquiring` | `Queued` | P1 live seam schedules a configured retry for an allow-listed transient failure. | Safe category/code, retry count, and next due UTC instant; no terminal result/evidence. |
| `Acquiring` | `Failed` | Normalised non-retryable or exhausted provider/configuration failure. | Terminal timestamp, failure category, safe message code. |
| `Processing` | `Succeeded` | Safe preview/provenance/result persistence completes. | Result reference, provenance, elapsed timings. |
| `Processing` | `Failed` | Processing/storage cannot safely complete. | Terminal timestamp, safe failure category/message. |

`Succeeded`, `NoData`, and `Failed` are immutable terminal states. `Cancelled` remains reserved for P1 and has no P0 transition. Each transition writes an `InvestigationEvent` with source mode and correlation ID.

The terminal evidence record may retain measured lifecycle context without fabricating a timing: current live-worker processing derives queue age only from sequence `0` (`Queued`) and the persisted `Acquiring` claim, retains the monotonic provider-acquisition duration when available, and records `0` automatic retries because the current worker does not schedule retries. Missing event history and fixture timings stay `unavailable`; neither is backfilled from a test clock or treated as zero. The nullable values are migration-protected so a downgrade cannot silently discard recorded queue/retry observations.

## Exactly-once boundaries

1. An authorised checkout GET re-reads the visible persisted selection, rediscovers the exact or deterministic fixture demonstration offer, creates a server-generated checkout-confirmation ID, and data-protects it together with the requester user ID, organisation ID, and role.
2. The antiforgery-protected confirmation POST must unprotect that envelope for the current requester and require its selection ID to match the route before invoking the durable checkout boundary.
3. Confirming checkout uses that server-issued ID inside one database transaction to create the order and one queued investigation. The service independently reauthorises and rediscovers the offer rather than trusting the envelope as a persistence command.
4. A unique constraint on the confirmation ID and a unique investigation-per-order rule make a repeated confirmation return the original logical order rather than add work.
5. The intended hardened worker will atomically claim only `Queued` investigations. A repeated delivery that sees any other state will be a no-op in P0.

This is intentionally smaller than a distributed message-broker design while still giving the thesis a durable idempotency boundary to test.

The completed `DEV-05` slice maps `PurchaseOrder` and its required one-to-one `Investigation`, including a unique checkout-confirmation key and a unique investigation-per-order key. A local disposable PostGIS run proves valid confirmation, sequential replay, no-offer/unknown-offer/unowned no-write paths, same-organisation analyst ownership, and buyer/analyst/order visibility rules. A `WebApplicationFactory`/PostGIS path proves the protected GET/POST envelope flow, safe no-offer/unowned responses, one-order sequential replay, and queued order-status rendering. A controlled two-caller test sends both confirmations past their initial replay lookup and proves unique-constraint recovery returns the same one order/investigation. `DEV-06` adds trusted embedded outcome resolution, proves opaque `outcome-no-data` reaches `NoData`, persists one successful result with selected-offer provenance, validates all six fixture failure descriptors, and persists the representative `failure-timeout` path as `Failed` with only a normalised category and safe message code. A failed investigation has no result and repeat delivery is a no-op. The successful result is exposed through a Buyer-own/Analyst-same-organisation result page plus separately reauthorised preview endpoint; failed result/preview routes safely return `404` while the protected order status renders `Failed`. The page exposes only safe selected AOI/date context, provenance, status, elapsed time, and simulated summary; it does not render raw preview references or marker-set IDs. `DEV-07` adds a separately embedded and validated fixture-marker catalogue: only exact `fixture` source-mode, result-ID, and marker-set matches yield a narrow marker ID/latitude/longitude/fixed-label map model. The protected result page uses that model for a read-only simulated-marker map; live, unknown, and mismatched results have no marker data. Atomic worker claiming, raw-provider redaction, retry policy, operator records, live acquisition, real-browser map/cancellation/accessibility, and expiring confirmation envelopes/persisted production data-protection keys remain unproven.

## Provider boundary

**December integration.** The DEV-09 design notes below describe earlier stages. [Web and Worker](../repository-map.md#live-checkout-and-protected-previews) now support configured live checkout with radar and opt-in optical previews. The [private deployment](../thesis/logbook.md#private-automatic-upgrades) remains fixture-only.

One provider contract exposes two operations:

```text
FindOffers(OfferSearchRequest) -> Offers | NoOffers | Failed(SafeFailure)
Acquire(AcquisitionRequest) -> Succeeded(Preview, Provenance) | NoData | Failed(SafeFailure)
```

`OfferSearchRequest` contains only AOI, date range, requested collections, and configured bounds. `AcquisitionRequest` contains the selected-offer snapshot and immutable effective run parameters.

| Normalised failure category | Current handling |
| --- | --- |
| `provider_unavailable` | In the P1 unregistered retry seam, queue again only while the explicit policy has one of two retries remaining; otherwise terminal `Failed` with a safe retry-later message. |
| `request_rejected` | Terminal `Failed` with safe request message. |
| `timeout` | In the P1 unregistered retry seam, queue again only while the explicit policy has one of two retries remaining; otherwise terminal `Failed` with a safe timeout message. |
| `authentication_or_configuration` | Terminal `Failed` or preflight live-disabled response; never expose a credential. |
| `rate_limited` | In the P1 unregistered retry seam, queue again only while the explicit policy has one of two retries remaining; otherwise terminal `Failed` with a safe later message. |
| `malformed_response` | Terminal `Failed` with safe invalid-response message. |
| `unexpected` | Terminal `Failed` with a generic safe message and correlated event. |

The target state has two implementations of the same contract: `FixtureDataProvider`, which reads only `fixtures/v1`, is deterministic, and has no network client; and `CopernicusDataProvider`, which may be constructed only when server-side live policy and credentials are explicitly enabled. Current fixture composition has not been rewired to the new contract.

**`DEV-09A` boundary:** `IInvestigationDataProvider` expresses asynchronous bounded `FindOffersAsync` and `AcquireAsync` operations with typed success, no-data, and closed diagnostic outcomes. `GuardedLiveDataProvider` is lazy and fail-closed: fixture, unknown, disabled, or incomplete live configuration returns only `authentication_or_configuration` before a provider is constructed or contacted. At that slice, the contract was an offline seam without HTTP, endpoint, credential, configuration binding, persistence, UI wiring, or a live test. It assumes the AOI and date range have already passed the existing trusted selection validation; future live composition must preserve that 25 km²/31-day boundary or enforce an equivalent guard before a real request.

**Current `DEV-09D`/`DEV-09E` boundary:** the concrete `CopernicusDataProvider` performs the bounded client-credentials exchange and Sentinel Hub catalogue search for `sentinel-1-grd`, now filtering catalogue discovery to IW dual-polarisation, high-resolution products. It forwards only the trusted polygon, fractional-second-inclusive dates, and maximum-offer count; rejects more than 512 AOI positions or an oversized request; caps token/catalogue responses; caches and invalidates tokens safely; validates root/item/collection/source/date/spatial metadata; and hashes the provider source into an application offer ID. For acquisition it additionally requires that the selected offer's UTC day remains in the trusted date range and its validated bounding box overlaps the original AOI, then emits one fixed 256×256 Process request for VV plus `dataMask`, IW/DV, high resolution, most-recent mosaicking, gamma-zero ellipsoid backscatter, orthorectification, and the Copernicus 30 m DEM. The response is capped at 2 MiB and may contain only regular `default.png` and `userdata.json` TAR members read without eager TAR-member copying. Projected metadata must identify only the exact selected source/time and state whether any rendered pixel had valid data; no-product/no-valid-pixel metadata becomes typed no-data, while unexpected successful HTTP statuses and archive/content/provenance mismatches fail closed.

`IProviderPreviewStore` separates validated preview bytes from the provider outcome. `FileSystemProviderPreviewStore` accepts only a bounded exact-size RGBA PNG; validates chunk framing/order/types, CRCs, legal IHDR fields, IDAT presence, bounded zlib scanlines/filter bytes, and end-of-file; rejects a dimension mismatch before publication; canonically re-encodes only those decoded scanlines while holding its exclusive bounded temporary handle; publishes atomically with private Unix permissions beneath an injected non-reparse root; and returns only `preview://v1/{token}.png`. Reads revalidate/canonicalize the opaque reference and byte-bound PNG; local paths and compressed trailing data never cross the boundary. The focused provider/process/storage suite passed `97` tests. A separately gated final live check produced one canonical 256×256 PNG of `28,668` bytes in `1,120 ms`, read it through the opaque reference, and deleted its temporary store. Neither the provider nor store is registered in Web or Worker composition. This is Process/storage evidence, not a confirmed customer order, deployment, native product download, or Sentinel-2 implementation.

**`DEV-09F-A` persistence-only boundary:** `ProviderTerminalOutcomeProcessor` is still unregistered and accepts only a tracked `PurchaseOrder` plus its matching `PersistedDataSelection`; configured `ProviderRequestBounds` enter through its constructor. It derives the investigation and immutable selected offer from the aggregate, requires their order/selection IDs, organisation, and exact live modes to agree, requires exactly the selected Sentinel-1 collection, reconstructs a valid at-most-31-day range containing the selected acquisition date, and converts only a valid hole-free SRID-4326 persisted polygon back to the provider-neutral AOI. It deliberately permits different order/selection owner IDs for the existing same-organisation Analyst purchase path. Only then does it construct the provider offer/request internally and contact the injected provider. No-data and closed failures use the established lifecycle/diagnostic paths. A valid success must match the selected source/time, approved opaque result/reference grammars, PNG metadata, byte bound, and fixed safe summary; persisted provenance is copied from the selected offer rather than provider text. `InvestigationResult.CreateLive` independently enforces that shape, fixes the source mode and non-detection summary, and stores no fixture marker set. `Investigation.CompleteSucceeded` also requires the result source to match the investigation. A synthetic-provider disposable-PostGIS test proves the explicit save/reload path; it does not prove preview-content re-read, deterministic result-ID derivation, database cross-field constraints, existing-schema migration, a real CDSE result, application composition, or customer display.

**`DEV-09F-B` operational-schema boundary:** `DataSelectionDbContext` now has an immutable pre-live baseline migration and a second migration whose only model change makes the selected-offer fixture outcome and result marker set nullable. `OperationalSchemaBaselineAdopter` is an explicit, unregistered code boundary for an older `EnsureCreated` database: it resolves the baseline migration's target model and EF product version, compares the six managed tables through PostgreSQL catalogue metadata, and writes the baseline history entry only inside a serializable advisory-locked transaction after an exact match. Unexpected table persistence or RLS/forced-RLS state, columns, types, nullability, key deferrability/validation, index access method/readiness/validity, foreign-key target schema/update/delete/match/validation, defaults, generated fields, or history fail closed. It is not a general repair tool and has no CLI/startup registration. Direct EF update is safe for empty/migration-managed databases; an old `EnsureCreated` database requires a planned-downtime runner to invoke the adopter first. The nullable down migration preserves fixture-only rows while restoring `NOT NULL`, refuses that reversal once live nulls exist, and the baseline down migration always refuses to drop adopted operational tables; backup restoration remains the operational rollback. The separately named migration-test profile requires the exact loopback database on port `54349`, and its legacy proof uses frozen historical DDL rather than the migration being tested. The isolated tests prove compatibility mechanics only, not an upgrade of the running demo or a production database.

**`DEV-09F-C` Worker-transaction boundary:** the unregistered live-order boundary takes no browser input or caller-supplied order, selection, investigation, or provider request. In a short PostgreSQL transaction it selects one exact-`live`, `Queued` investigation using `FOR UPDATE SKIP LOCKED`, loads its lifecycle events, appends the `Acquiring` event, saves, and commits before any provider I/O. That committed compare-and-claim is the replay/concurrency boundary: only the winner may contact the provider; concurrent workers skip the locked row and later see it as non-queued, while subsequent deliveries of any active or terminal row are no-ops. The winning transaction then opens a fresh context, reloads the confirmed order, immutable selected offer, linked selection, investigation, and events, and lets the existing trusted processor reconstruct all provider inputs from that persisted state. A typed success, no-data, or closed failure is saved together with its terminal lifecycle event (and result where applicable) by one `SaveChanges` transaction. No database transaction is held across provider I/O. If cancellation, an untyped exception, or terminal persistence failure occurs after the claim, the persisted state remains `Acquiring`; the boundary must not call the provider again. `DEV-09F-E` adds the only exception to the former compensation deferral: a successful provider preview that cannot be durably referenced because that terminal save failed is best-effort deleted. The distinct P1-03 staging-retention seam and malformed/poison-work quarantine remain outside this transaction. Fixture processing and the default fixture composition remain unchanged. They do not register a real provider, enable live orders in Web/Worker composition, or create a customer presentation route.

**`DEV-09F-D` source-aware result boundary:** the existing authorised `/results/{orderId}` route remains the sole browser-facing read boundary. A completed `fixture` result retains the existing simulated title, preview, and optionally trusted fixture markers. A completed `live` result instead renders a distinct Sentinel-1 preview title, its already safe selected-offer provenance/time, and the fixed no-vessel-detection scope; no fixture marker catalogue is consulted and no marker map is emitted. In both modes, only Buyer-own and same-organisation Analyst access can reach the result. The view model exposes neither `ResultId` nor `PreviewReference`, so an opaque `preview://v1/...` key cannot become a public file path or URL. The fixture preview provider remains the only provider registered in Web; a live preview therefore gets the same authorised safe `404` as an unavailable asset. This deliberately proves source-aware presentation without composing filesystem preview storage, the real adapter, credentials, or a live order path. The separate P1-03 staging-retention seam does not change that: actual live image delivery still needs an explicit composition decision and poison-work policy.

**`DEV-09F-E` preview-compensation boundary:** `IProviderPreviewStore.DeleteAsync` accepts the same opaque reference grammar as reads. The filesystem implementation first validates the exact lowercase random token, rechecks that the configured private root is a directory rather than a reparse point, and refuses absent or reparse-point candidate paths; it can delete only the resulting `{token}.png` file. When the terminal `SaveChanges` following a typed provider success fails, the unregistered worker attempts this delete with `CancellationToken.None`, logs only a fixed warning if the attempt itself fails, and rethrows the original persistence fault. It does not change the durable `Acquiring` state, call the provider again, or delete any preview after a successful persistence transaction. This compensates one known orphan condition. P1-03 separately removes only exact stale private staging names; successfully referenced previews still have no expiry, and malformed/poison work remains unquarantined.

**`P1-03` private staging-retention boundary:** `FileSystemProviderPreviewStore.CleanupTemporaryFilesAsync` considers only an exact `.preview-{32-lowercase-hex}.tmp` name under its already private non-reparse root and only when it is older than the injected cutoff. It skips final `{64-hex}.png` previews, all unknown names, directories, and reparse points. `PreviewTemporaryFileRetentionCycle` runs the injected 24-hour maximum-age policy and returns only aggregate eligible/deleted/failed counts. Each cycle writes a separate `PreviewTemporaryFileCleanupAudit` with its UTC time, cutoff, counts, and a fixed `completed` or `cleanup_failed` outcome; the record contains no path, opaque reference, raw exception, or investigation foreign key. An I/O or access failure becomes a `cleanup_failed` audit and cannot alter an already successful investigation or result. The generated migration refuses to drop stored audits during downgrade. `PreviewTemporaryFileRetentionWorker` expresses the one-hour recurrence but neither it, the cycle, nor filesystem store is registered in Web/Worker composition. This is a safety seam for future composition, not preview delivery, final-preview expiry, live scheduling, or production storage.

## First executable red-to-green sequence

Once Gate A is approved, create only `DarkVessels.Domain` and `DarkVessels.Domain.Tests`, then implement this sequence:

1. Reject a reversed `DateRange` (`AT-SEL-02`).
2. Move a queued investigation to acquiring with deterministic time (`AT-LIFE-01`).
3. Reject a further transition from a terminal state (`AT-LIFE-02`).
4. Repeated checkout confirmation creates one order and one queued investigation (`AT-CHK-02`).
5. The same fixture selection returns known offers without network use (`AT-OFFER-01`, `AT-FIX-01`).
6. Persist and reload one known AOI in real PostGIS (`AT-SEL-01`).

No production project or generated placeholder test is created before that sequence begins.
