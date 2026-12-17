# SON-02 · DarkVessels issue inventory, 17 December 2026

[Main summary](https://sonarcloud.io/summary/overall?id=mitanuriel_DarkVessels&branch=main) and [activity](https://sonarcloud.io/project/activity?id=mitanuriel_DarkVessels) showed a passing gate, two analysis warnings and a 20:28 analysis (browser time) of d14e6cdd0fb9f807fc2b1b1449ca4e925def4c38. Overall open counts were 0 security, 3 reliability and 119 maintainability. The quality profile changed since the preceding analysis. Age alone cannot establish when a problem entered the code.

Compared with integrated develop ada9060c2f0effa767d3c9753d3f0284a9de382a, Git tree IDs match for src (443addf8) and tests (18c44bcf). No finding was already removed by a source change. These links follow the live project. Only a later main analysis can establish closure on main.

## Reliability · three medium C# issues, five Sonar minutes each

- [S6966](https://sonarcloud.io/project/issues?open=AaHK_OPoaD4JwQmY3X1W&id=mitanuriel_DarkVessels) Web/Program.cs:191. The entry point already awaits conditional fixture seeding. Run synchronously occupies its caller until shutdown. Await RunAsync at the same point to keep host lifetime and middleware order. Existing health endpoint tests exercise host startup, anonymous responses and factory disposal. No observed outage or deadlock.
- [S1244 X](https://sonarcloud.io/project/issues?open=AaHK_OPeaD4JwQmY3X1P&id=mitanuriel_DarkVessels) and [S1244 Y](https://sonarcloud.io/project/issues?open=AaHK_OPeaD4JwQmY3X1Q&id=mitanuriel_DarkVessels) Web/Selections/SelectionReviewAoiGeoJsonSerializer.cs:43. Both tests enforce exact closure of emitted positions. A tolerance could admit an open ring if earlier validity checks changed. Use NetTopologySuite Equals2D without tolerance. Independently perturb longitude and latitude by one representable step and expect no geometry with stored_aoi_not_renderable. Different Z values must still produce a closed XY ring. The public tests cover the whole guard including IsValid. They do not isolate each internal predicate.

P1, about 1–2 hours including tests and review. All three are addressed as internal improvements. Characterisation passed before editing, with no demonstrated product defect.

## Maintainability · 119 unique keys across 28 rules

[Open and confirmed inventory](https://sonarcloud.io/project/issues?impactSoftwareQualities=MAINTAINABILITY&issueStatuses=OPEN%2CCONFIRMED&id=mitanuriel_DarkVessels) loaded 50, 100, then 119 results. Of these, 53 concern tests and 66 concern source including three migration locations. File stems and line numbers refer to the baseline. Minutes are Sonar estimates for each row. Zero means no imported estimate. Six targets in this Web slice leave 113 deferred. No issue state or gate changes.

### Native rules · 48 findings, 311 minutes

| Rule | Count | Minutes | Locations and decision |
| --- | ---: | ---: | --- |
| JS test cases | 4 | 20 | tests/client/{home-map,result-map,selection-map,site-navigation}.test.mjs. Blocker labels reflect unrecognised top-level Node assertions. client-checks.mjs imports all four and npm run test:client passed. Retain checks. |
| C# cognitive complexity | 10 | 60 | OperationalSchemaBaselineAdopter 233 (19), PostgresOperationalSchemaBaselineSession 233/329 (26/17), CopernicusDataProvider 203/750 (22/16), CopernicusProcessArchive 28 (24), ProviderPreviewStore 126/363/485 (16/16/34), PreviewTemporaryFileRetentionWorker 18 (17). P2 below. |
| C# empty method | 1 | 5 | Account/Login.cshtml.cs 16. Empty GET renders the form. Leave authentication handlers alone. |
| C# parameter count | 6 | 120 | CheckoutConfirmation 90/161/217/257 and InvestigationEvent 14/63. Real argument-order risk. Changing domain constructors and factories needs separate contract review. |
| C# unused private member | 1 | 2 | FixtureUserCatalog 29. Deserialisation populates Users via init. Keep it. |
| HTML prefer native tag | 5 | 25 | Pages/Index.cshtml 19/28, Selections/New 30, Results/Details 80, Selections/Details 24. Dynamic Leaflet regions, fallback status and map image roles need keyboard, accessible-name and assistive-technology checks before changing elements. |
| C# nested ternary | 1 | 5 | Orders/Details.cshtml 28. Preserve three review labels until rendered order-state cases cover them. |
| JS nested ternary | 1 | 5 | selection-map.js 225. **Change** remaining count and noun together. Check one and two points left. |
| C# utility class | 1 | 10 | Program 193. See ASP0027 below. |
| C# explicit caller arguments | 3 | 6 | CheckoutConfirmation 14/15 and CheckoutConfirmationService 143. Removing names changes exception parameter labels, including createId vs id. |
| C# LINQ loops | 2 | 10 | FixtureOfferProvider 65, Register.cshtml.cs 76. Style only. Keep explicit iteration. |
| C# duplicated strings | 2 | 8 | **Change** GeoJsonPolygonInputParser 27 to reuse one error code at five sites. Keep schema_name in PostgresOperationalSchemaBaselineSession 253 until the baseline query review. |
| C# empty classes | 3 | 15 | CopernicusProcessArchive 7, LiveProviderContract 249/257. Marker records distinguish outcomes. Removing them changes contracts. |
| C# redundant null forgiveness | 4 | 4 | **Change** Selections/New.cshtml.cs 85. Defer ProviderTerminalOutcomeProcessor 106/111/125 to the provider slice, preserving compiler flow checks. |
| C# merge Include chain | 1 | 1 | ConfirmedLiveOrderWorkerTransaction 84. Requires database query and transaction verification. |
| C# log caught exception | 1 | 5 | ConfirmedLiveOrderWorkerTransaction 131. Preserve sanitised compensation logging. Raw exceptions may disclose sensitive paths or payloads. |
| C# static members | 2 | 10 | RequestingUserFactory 11, GeoJsonPolygonInputParser 12. Public instance APIs, avoid caller and injection churn. |

### Imported Roslyn diagnostics · 71 findings, zero reported minutes

| Rule | Count | Locations and decision |
| --- | ---: | --- |
| CA1859 | 17 | **Change** SelectionReviewAoiGeoJsonSerializer 42/45 by inlining closure and using the existing array. Defer speculative type narrowing in FixtureOfferProvider 48, SafeOperationalDiagnosticRecorder 159, FixtureOfferCatalog 135/202/453, FixtureSafeMessageCatalog 55, FixtureOutcomeCatalog 73, New.cshtml.cs 93, FixtureOfferProviderTests 101, OperationalSchemaMigrationTests 450, PostgresOperationalSchemaBaselineSession 234/330/409/483 and SelectionDraftValidator 64. |
| CA1861 | 7 | InitialOperationalSchemaBaseline 159/164, AddBoundedLiveRetries 30, OperationalHealthContractTests 27/30/34/34. Preserve historical migration code and local expected arrays. |
| CA1822 | 6 | ProviderTerminalOutcomeProcessor 138, PostGisCheckoutWebFactory 24/58/72, PostGisSelectionWebFactory 60/79. Low-value member binding change. |
| CA1873 | 1 | PreviewTemporaryFileRetentionCycle 64. Simple audit count read in an unregistered path. No measured bottleneck. |
| CA1869 | 1 | **Change** FixtureUserCatalog 13. Reuse case-insensitive options without changing the manifest contract. |
| ASP0027 | 1 | Program 193. WebApplicationFactory references Program across assemblies. Verify alternate test entry point separately before removing the public partial declaration or changing visibility. |
| xUnit2032 | 18 | FixtureOfferProviderTests 58, DataSelectionModelTests 17/32, PurchaseOrderModelTests 18/19/24/25/48/49/50/68/69/72/74/76/101/103/105. Assertion naming only. Keep assignability. |
| xUnit1042 | 5 | AoiAreaLimitTests 16, RequestedCollectionsTests 88, Wgs84PolygonInputTests 57, FixtureResultMarkerCatalogTests 144, HierarchyBackLinkTests 28. Typed rows improve compile-time checking. Compare discovered cases in a separate test change. |
| CA1826 | 1 | SafeOperationalDiagnosticRecorderTests 64. Indexing style. |
| xUnit2022 | 2 | CopernicusLivePreviewTests 81/84. Negation style. No live execution. |
| SYSLIB1045 | 12 | DemoRegistrationTests 384, SelectionAccessTests 246, UnauthenticatedAccessPostGisTests 68, OrderIndexTests 151, MapFirstShellTests 131, ResultDetailsTests 357, SelectionCreationPostGisTests 134, SelectionDetailsAccessTests 140, SelectionDraftFormTests 282, SelectionOfferReviewTests 127, SelectionReviewMapTests 114/127. Test regex generation requires partial declarations without demonstrated benefit. |

## Follow-up priorities

- P2. Budget 1–2 days for offline malformed PNG, archive, size-limit and cancellation cases before splitting preview parsing and acquisition. Start with TryCanonicalizePng (34 against 15). Keep rejection order, resource bounds, redaction and cleanup intact. Use a separate day for database snapshot and constraint readers with disposable PostGIS. These are control-flow risks, with no confirmed incorrect result.
- P2. Allow 4–8 hours each for domain argument design and map accessibility review. Preserve contracts and seek scope approval for changes to them.
- P3. The included Web cleanup takes roughly an hour with tests. Allow 2–4 hours for a future typed-row change. Revisit naming, performance suggestions and intentional patterns only with relevant evidence. Avoid mechanical changes to generated migrations or test frameworks.
