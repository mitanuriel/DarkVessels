# 005 — Technical plan

Read the [specification](specs.md), [test-first tasks](tasks.md) and [acceptance examples](../../verification/acceptance-catalogue.md#sentinel-2-preview-scenarios--change-005). Approved for offline implementation. Use the existing DKK 1,250 simulated live quote for either collection.

## Why this change is needed

The [initial MVP](https://github.com/mitanuriel/DarkVessels/blob/be1d6568410825f8841025338c4d5b7dd5b79462/docs/requirements/specs.md#L25-L28) allowed both missions with a possible reduction to radar only. The [first plan](https://github.com/mitanuriel/DarkVessels/blob/be1d6568410825f8841025338c4d5b7dd5b79462/docs/requirements/plan.md) deferred optical work. [Change 002](../002-live-preview-checkout/specs.md) explicitly excludes live Sentinel-2. The [active baseline](../../active/specs.md) retains US-01 AC3 for both collections and extends the earlier radar-only live policy. The [fixture contract](../../verification/fixture-contract.md) already supports both. TDD-05 was resolved by change 005.

Keep a single live collection per selection to avoid doubling the search budget and mixing two independently ranked result sets. Retain the five-offer bound, earliest UTC first and source ID as tiebreaker. Selecting a collection is separate from changing the server's source policy.

## Implementation boundaries after approval

1. **Configuration and selection.** Keep current live installations radar-only until explicitly enabled for optical. Check the same allow-list in Web and Worker. Review Web Program, New, selection-map.js, live offer discovery, provider request validation and terminal processing. Preserve fixture multi-selection. Keep PostGIS as the geographic authority.
2. **Contract before code.** Extend the [outbound projection](../../contracts/copernicus-sentinel-hub.openapi.yaml) with collection-specific request and response alternatives on the shared Catalog and Process paths. Preserve existing operation IDs and authentication. Keep the health contract untouched. Map internal `sentinel-2` to `sentinel-2-l2a`. Omit radar-only IW, DV and resolution filters from optical requests. Accept missing tile cloud information as unknown. Validate supplied percentages as finite values from 0 to 100. Never replace unknown with zero.
3. **Order identity.** Bind the collection and product to the trusted offer, persisted AOI and dates. Revalidate at confirmation. Retain cloud context for later reads without catalogue access. Store a nullable cloud percentage on the selected offer. Refuse downgrade if a value would be lost. Old radar orders must reopen unchanged.
4. **Provenance before publication.** Establish the mapping from the catalogue item to the actual contributing Process tile and UTC timestamp using documented metadata and controlled examples. The radar-specific `sentinel1ProductId` does not establish optical identity. A time window or bounding box alone is insufficient. Block optical enablement until single-product attribution is demonstrable. Reject ambiguous, mixed or unverifiable contributors.
5. **Rendering.** Use reflectance bands B04, B03 and B02 as RGB with a fixed 2.5× reflectance display stretch and dataMask as alpha. Test an independently specified colour patch. Preserve transparent gaps. Do not equate cloud cover with absent data. Keep the existing PNG and metadata archive checks, private storage, 20 s search and 90 s acquisition deadlines. Cap each outgoing JSON body at 64 KiB and the PNG at 2 MiB. Keep credentials, scripts and provider settings server-side.
6. **Presentation.** Audit home, navigation badge, offers, checkout, progress, order, result summary, shared viewer, alt text and download name. Derive imagery wording from the verified collection. Reuse [003](../003-rectangle-selection/specs.md) and [004](../004-scene-viewer/specs.md) including automatic completion. Keep all existing authorisation and no-store checks.
7. **Evidence.** Keep optical and radar observations separate by collection, product, AOI, observation time, preview dimensions, bytes, elapsed time and outcome. A 5 km wide footprint across 256 pixels averages about 19.5 m per output pixel even though the optical RGB bands are sampled at 10 m. Never infer increased resolution, local cloud fraction or detection accuracy from a successful render.

## Reference material

- [ESA Sentinel-1 instrument](https://www.esa.int/articles/about-us/directorates/earth-observation-programmes/copernicus/sentinel-1/instrument) explains day and night radar imaging through cloud.
- [CDSE Sentinel-2 L2A](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html) documents the collection, RGB band spacing, data mask and tile-level cloud semantics.
- [Sentinel Hub true colour](https://custom-scripts.sentinel-hub.com/custom-scripts/sentinel-2/true_color/) documents visible-band mapping.

The [CDSE metadata example](https://documentation.dataspace.copernicus.eu/notebook-samples/sentinelhub/getting_started/custom_scripts/2_multi_temporal_evalscripts.html) shows sentinel2ProductId and date on L2A tiles. Match these against the selected ID and UTC time. Allow only an optional terminal .SAFE extension. Reject mixed contributors. Live compatibility remains unverified.
