# DarkVessels — Fixture Contract v1

**Status:** Approved at Gate A on 2 November 2026; fixture values remain configurable\
**Tasks:** `TDD-03`\
**Purpose:** Define the safe, deterministic data used by default tests and demonstrations before any application code or live Copernicus call exists.

**Related documents:** [acceptance-test catalogue](acceptance-catalogue.md) · [traceability matrix](../../docs/testing/traceability.md) · [test strategy](../../docs/testing/test-strategy.md)

## Contract rules

1. The default source mode is `fixture`; it never contacts Copernicus or needs live credentials.
2. Fixture data is versioned under [`fixtures/v1`](../../fixtures/v1) and may be safely committed to the school repository.
3. All identifiers, timestamps, outcomes, and marker positions are deterministic.
4. Fixture preview references use the opaque `fixture://` scheme. UI code must not expose local filesystem paths.
5. Test credentials are created by the test host or injected through an untracked test environment. No password is committed in a fixture file.
6. Fixture data represents a simulated platform demonstration, not genuine vessel detection, AIS data, or an operational data source.
7. A self-registered fixture-demo identity is a runtime Identity record, not a committed fixture user. It receives only Buyer and a server-generated private organisation identifier; no real personal data, password, role choice, or existing organisation membership is stored in fixture files.

## Approved initial test configuration

These values are deliberately small and configurable. They were approved at Gate A; later configuration can change a value without changing the test intent because boundary cases are expressed relative to the configured value.

| Configuration key | Provisional value | Test/design reason |
| --- | ---: | --- |
| `RequestBounds:MaxAoiAreaKm2` | `25` | Makes the source-side area limit visible and safe for a mock platform. |
| `SourcePolicy:Mode` / `SourcePolicy:LiveEnabled` | `Fixture` / `false` | The current bounded source-policy snapshot is fixture-only; any live configuration is rejected until the controlled live-provider slice exists. |
| `DemoRegistration:Enabled` | `false` by default; `true` only in an explicit seeded fixture-demo profile | Enables the narrow Buyer-only account route only when fixture identity seeding and fixture source mode are active; it is not production registration. |
| `Authentication:PersistentLoginDays` | `30` in the local fixture profile; accepted range `1..90` | Gives an explicit `Keep me signed in` choice a bounded protected-cookie lifetime; leaving it unchecked remains session-only and never stores a password in the cookie. |
| `RequestBounds:MaxDateRangeDays` | `31` inclusive calendar days | Supports the validated `2024-09-09` through `2024-10-09` example. |
| `RequestBounds:AllowedCollections` | `sentinel-1`, `sentinel-2` | Matches the validated product scope. |
| `RequestBounds:MaxOffersPerSelection` | `5` | Keeps review and tests deterministic. |
| `Preview:MaxWidthPixels` / `MaxHeightPixels` | `1024` / `1024` | Human-readable, presentation-safe preview boundary. |
| `Preview:MaxBytes` | `2 MiB` | Limits mock result storage and transfer. |
| `Worker:MaxConcurrentInvestigations` | `1` | Appropriate initial bound for one worker and a solo project. |
| `Worker:Name` / `Worker:PollIntervalSeconds` | `fixture-investigation-worker` / `10` | Stable one-row heartbeat key and sequential fixture-worker poll cadence. |
| `Readiness:WorkerHeartbeatMaximumAgeSeconds` / `Readiness:DatabaseProbeTimeoutSeconds` | `60` / `2` | A worker heartbeat must be newer than the configured age, and the local database readiness probe remains bounded. |
| `Provider:OfferSearchTimeoutSeconds` | `20` | Bounds a catalogue request. |
| `Provider:LiveAcquisitionTimeoutSeconds` | `90` | Conservative on-demand preview limit. |

### Date and collection semantics

- User-facing dates are inclusive `DateOnly` values. A valid range has `end >= start`; its inclusive length must be no more than `MaxDateRangeDays`.
- The provider adapter later converts that range to the precise source-query interval required by the provider. Domain tests never depend on a provider-specific date format.
- A selection may request Sentinel-1, Sentinel-2, or both. Each offer and each resulting order represents one source collection and one selected offer.
- Fixture mode supports both collections. The controlled live implementation begins with Sentinel-1; Sentinel-2 live work remains conditional on schedule.

## Fixture identities and ownership

| Fixture user ID | Organisation ID | Role | Primary test use |
| --- | --- | --- | --- |
| `buyer-a` | `org-alpha` | Buyer | Own-record happy path and mock checkout. |
| `buyer-b` | `org-alpha` | Buyer | Same-organisation but different-owner denial. |
| `analyst-a` | `org-alpha` | Maritime analyst | Organisation-wide result visibility. |
| `buyer-c` | `org-beta` | Buyer | Cross-organisation denial. |
| `operator-a` | `platform` | Platform operator | Redacted operational diagnostics only. |

The approved P0 operator boundary is deliberately conservative: an operator may inspect cross-organisation **redacted operational records and health**, but not customer AOIs, previews, or full result details. It still requires implementation and access tests.

The embedded identities remain deterministic inputs for ownership tests. A user created through the explicit fixture-demo registration page is persisted only in that local Identity database, receives a fresh `demo-org-*` identifier, and must never be added to this committed fixture catalogue.

## Fixture cases

| Fixture case | Inputs / files | Deterministic expected result |
| --- | --- | --- |
| `selection-valid-s1` | Valid small WGS84 AOI, Sentinel-1, `2024-09-09` through `2024-10-09` | One Sentinel-1 offer, success preview, simulated markers. |
| `selection-valid-both` | Valid small WGS84 AOI, Sentinel-1 + Sentinel-2 | One offer per collection; checkout selects one. |
| `selection-no-offer` | Valid bounded AOI/date/collection | Empty offer set; no checkout, order, or job. |
| `selection-valid-no-data` | Valid bounded AOI/date/collection | One selectable offer; acquisition becomes terminal `no_data`. |
| `selection-invalid-bowtie` | Self-intersecting polygon | Field-level geometry rejection; no persistence. |
| `selection-over-area` | Polygon exceeding the configured area limit | Bounds rejection; no offer search, order, or job. |
| `date-reversed` | End before start | Field-level date rejection. |
| `date-over-limit` | Inclusive date length over configured limit | Bounds rejection. |
| `failure-*` | Controlled provider outcome | Normalised terminal failure category and safe message code; no raw provider payload. |

## Required fixture contents

| Path | Content |
| --- | --- |
| [`manifest.json`](../../fixtures/v1/manifest.json) | Schema version, source policy, fixed clock, configuration, and file inventory. |
| [`organisations.json`](../../fixtures/v1/organisations.json) | Safe organisation IDs/names. |
| [`users.json`](../../fixtures/v1/users.json) | User IDs, role memberships, and credential-injection policy only. |
| [`selections.geojson`](../../fixtures/v1/selections.geojson) | Valid, no-offer, no-data, invalid, and over-limit AOIs. |
| [`offers.json`](../../fixtures/v1/offers.json) | Bounded deterministic offer metadata, explicit simulated quote, fixture outcome ID, and fixture-case mapping. The current JSON field `selectionId` identifies the versioned fixture case, never a generated persisted selection ID. |
| [`outcomes.json`](../../fixtures/v1/outcomes.json) | Success, `no_data`, and normalised failure outcomes. |
| [`markers.geojson`](../../fixtures/v1/markers.geojson) | Known simulated/demo marker coordinates. |
| [`safe-errors.json`](../../fixtures/v1/safe-errors.json) | Embedded public-safe message catalogue, fixed generic diagnostic fallback, and an inert redaction sentinel. |
| [`previews/fixture-s1-demo.svg`](../../fixtures/v1/previews/fixture-s1-demo.svg) | A deliberately simulated, human-readable preview asset. |

## Change and use policy

- Any fixture behaviour change increments the fixture version or records a compatible manifest revision and updates its linked acceptance scenario.
- Test code reads fixture IDs and configuration names rather than copying values into individual tests.
- Runtime matching derives the trusted fixture-case ID from persisted fixture-mode selection values; it must never accept a generated selection ID or a browser-supplied fixture-case ID as an offer lookup key.
- The embedded fixture catalogue validates v1 manifest/configuration, valid fixture AOIs, offer-set coverage, source mode, collection compatibility, dates, and safe bounding boxes at load time. A match requires exact `fixture` source mode, valid SRID-4326 AOI topology, exact inclusive dates, and the same non-duplicate collection set; it never falls back to a live provider.
- Each selectable fixture offer includes a positive, uppercase-currency `simulatedQuote` explicitly labelled as simulated with no payment, plus an opaque fixture `outcomeId`. The catalogue constructs both only from trusted embedded JSON; a browser must never submit a price, currency, fixture outcome, or fixture-case ID.
- The fixture outcome catalogue embeds and validates the v1 manifest and `outcomes.json`, then resolves only trusted opaque outcome IDs. The executable processor handles `no_data`, successful fixture results, and the six supported normalised failure descriptors. For a success, result metadata comes from the descriptor, while source mode, source identifier, and acquisition time come only from the immutable selected-offer snapshot; descriptor-level provenance is validated for contract integrity but is not persisted. A failure persists only its required category and safe message code, creates no result, and cannot be reprocessed once terminal. Fixture descriptors contain no raw provider payload, credential, or exception text; proving redaction of those live inputs remains later controlled-provider and operations work.
- The embedded safe-message catalogue validates the manifest's `safeErrors` reference and reads only the `messages` map. Its fixture `redactionSentinel` is validated but never returned. A controlled diagnostic boundary accepts transient raw input only to classify its closed diagnostic kind, drops the raw fields, resolves allow-listed code/text, and returns the fixed `diagnostic_details_unavailable` fallback for an unknown code or kind. Its local tests use the sentinel; this does not turn synthetic fixture input into a real-provider or real-secret claim.
- The protected fixture result route resolves only the known opaque preview reference through an application-managed endpoint after reauthorising the order. The separately embedded marker catalogue validates `markers.geojson` and resolves a marker only for an exact persisted `fixture` source mode, result ID, and marker-set ID match. The Razor marker data attribute emits only the safe marker ID, WGS84 latitude/longitude, and fixed simulated-demo label; the page never renders a `fixture://` reference, marker-set ID, result ID, owner, organisation, or raw fixture path. Live, unknown, and mismatched results receive no markers.
- The 12 November 2026 purchase-flow refinement is recorded as a compatible service-layer extension, not a mutation of the embedded v1 resources: `FixtureOfferCatalog` still exact-matches v1 and still returns an unmatched result for different semantics.
- `FixtureDemonstrationOfferDiscoveryService` consumes that exact result. It preserves every matched case first, including `selection-no-offer`, then creates one deterministic option per requested collection only for an otherwise-unmatched selection that is still valid under fixture source mode, WGS84 topology, collection, and date-limit policies. Invalid or live selections remain fail-closed.
- A generated option ID and source identifier are bound to the persisted selection ID and collection; its acquisition time lies deterministically inside the requested dates, its spatial context is the trusted AOI envelope, and its quote is fixed server-side. It uses opaque `outcome-no-data`, so an arbitrary AOI never inherits the known Denmark success preview or marker set. The browser supplies none of these fields.
- A default test must fail if fixture mode tries to construct a live provider or make a network call.
- Fixture timings may be absent or deterministic, but they must never be reported as measured production performance.
- The protected result-map slice uses the same reauthorised result boundary and a read-only Leaflet contract. Its deterministic Node test executes the narrow client guards and safe fallback paths with fake DOM/Leaflet objects; it does not prove a browser-executed map, tile availability, or accessibility experience.

## Gate A decisions

1. The approved request bounds are appropriate for the initial mock platform and remain configuration-derived.
2. The conservative platform-operator boundary is approved for P0.
3. One-or-both collection selection with one collection per purchased offer is approved.
4. Sentinel-1-first live delivery is approved while fixtures retain both collections.
