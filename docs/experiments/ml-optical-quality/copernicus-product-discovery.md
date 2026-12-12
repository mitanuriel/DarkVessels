# Copernicus L2A product discovery evidence

**12 December 2026 · OPT-COPERNICUS-METADATA-01 · Catalogue match verified**

The owner approved the [CloudSEN12+ sample-access evidence](cloudsen12-sample-access.md) and authorized a metadata-only discovery. The sample, measured results and diagnostic acquisition exclusions carry forward unchanged. No credentials were opened, no product package or imagery was acquired, and no Sentinel Hub Catalog or Process call, fitting or MARIDA evaluation was made.

## Catalogue match

The public OData Catalogue returned exactly one online Sentinel-2 L2A product for the CloudSEN12+ parent's acquisition prefix, relative orbit and tile. A separate bounded time-window search returned the same result. A corresponding reprocessed L1C entry shares the datatake and orbit metadata. [OData Catalogue API](https://documentation.dataspace.copernicus.eu/APIs/OData.html)

| Field | Verified value |
| --- | --- |
| Exact L2A product | `S2A_MSIL2A_20191207T100411_N0500_R122_T31NFH_20230609T191708.SAFE` |
| OData ID and availability | `ba788b5b-39d5-4970-b656-5361057c7fb4`, `Online=true` |
| Platform, tile and orbits | Sentinel-2A MSI, `T31NFH`, relative orbit 122, absolute orbit 23285 |
| OData sensing | `ContentDate.Start` and `beginningDateTime` both `2019-12-07T10:04:11.024000Z`. The `20191207T101429` time token in the diagnostic patch key appears in the L2A and L1C datastrip IDs. The sample footer's `2019-12-07T10:19:00Z` remains a separate timestamp. |
| Processing | L2A `S2MSI2A`, baseline `05.00` (`N0500`), processed `2023-06-09T19:17:08Z`. Datastrip `S2A_OPER_MSI_L2A_DS_S2RP_20230609T191708_S20191207T101429_N05.00`. |
| Cross-check | The N0500 L1C product `S2A_MSIL1C_20191207T100411_N0500_R122_T31NFH_20230609T120524.SAFE` shares group `GS2A_20191207T100411_023285_N05.00`, sensing time, orbit and tile. It corroborates the observation. The CloudSEN12+ recorded parent itself is N0208. |
| Coverage | Local GDAL/SQLite verified the L2A and matched L1C polygons are valid and cover the entire densified EPSG:32631 crop `[641040,734480,643600,737040]`. The crop area is 6,553,600 m² and the minimum distance to either catalogue footprint boundary is 41.04 km. This is footprint coverage. |

## Calls and resource accounting

Only HTTPS GETs to `catalogue.dataspace.copernicus.eu/odata/v1/Products` and its product-by-UUID resources were allowed. No download links were followed. The reader admitted JSON only, enforced per-response and cumulative body caps while streaming, and ran under an overall deadline. All five responses were HTTP 200 without redirects or retries.

| Request | Purpose | Body bytes |
| --- | --- | ---: |
| `Products` | L2A filename prefix `S2A_MSIL2A_20191207T100411_`, tile/orbit fragment `_R122_T31NFH_` | 868 |
| `Products` | Equivalent L1C prefix and fragment | 858 |
| `Products(ba788b5b-39d5-4970-b656-5361057c7fb4)` | L2A details with `$expand=Attributes` | 3,636 |
| `Products(8714d622-f951-4f28-9f97-2d9d07d0a85e)` | L1C details with `$expand=Attributes` | 3,455 |
| `Products` | L2A tile/orbit search with sensing start in `[10:00,10:25)` UTC on 7 December 2019 | 868 |

**Actual: 5 attempts, 9,685 inbound bytes and 86.465 seconds**, within the 8-attempt, 2 MiB and 300-second limits. Maximum observed fetcher RSS was 30,785,536 bytes and the local verification process reported 80,707,584 bytes maximum RSS. The sampled experiment-file footprint across both retained investigations peaked at 39,706,624 bytes. The destination volume had 30,568,837,120 bytes free at admission and 29,828,366,336 bytes at settlement. The run is settled in the aggregate ledger with zero additional patches or Process attempts. Carry-forward usage including the earlier offline allowance and sample probe is **349.799 seconds, 3,638,702 inbound bytes, 22 attempts, one development patch and zero Process attempts**.

Raw JSON and the geometry verification are local under `~/Library/Application Support/DarkVessels/ml-optical-quality/copernicus-metadata-discovery-01/`. The L2A details SHA-256 is `6e9df407f76fdab514b25990d26de32a99c1306a5903071aa549457e245cc702`. The two independent L2A searches returned byte-identical selected metadata with SHA-256 `c5d00f6c321b5bd615dfb0037d928db828647c317a59f65ccc92a325e0aec9c2`.

## Protocol changes proposed for owner approval

1. **Pin the exact SAFE name in TILE pre-filtering.** Use strict equality on `scenes.tiles[].sentinel2ProductId` in `preProcessScenes`. The official CDSE example shows both `productId` and `sentinel2ProductId` holding the SAFE name. Require agreement with the generic field when present. Reject missing IDs, mismatches and duplicate matches. Record `dataPath` and `shId` as evidence only, and check the returned product ID again before accepting the archive. This is Evalscript scene filtering, with no undocumented `dataFilter.productId` parameter. The behavior on this exact tile remains a check for the approved run. [CDSE product-ID field announcement](https://forum.dataspace.copernicus.eu/t/update-introduction-of-product-ids-in-scenes-tiles-metadata/3758) · [Official L2A scene metadata example](https://documentation.dataspace.copernicus.eu/notebook-samples/sentinelhub/getting_started/custom_scripts/2_multi_temporal_evalscripts.html) · [Evalscript pre-filter contract](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Evalscript/Functions.html)
2. **Use one fixed 25-minute window, 10:00–10:25 UTC.** The previous ±1-second proposal assumed the OData datatake time and Sentinel Hub tile timestamp were interchangeable. The provider example shows they can differ by minutes. The bounded OData window identified the exact product, covers the documented timestamp fields and remains within the provider's recommended sub-50-minute interval. Exact SAFE filtering prevents a change of scene. Keep one bounded Catalog check and one Process attempt. [L2A search interval guidance](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html#collection-specific-constraints)
3. **Treat processing lineage as a compatibility check.** N0500 reprocessing can change geometry, surface reflectance and scene classification relative to earlier processing. The sample records an N0208 L1C parent, while its exported L2A TIFF does not record an exact L2A processing baseline. The metadata establishes a common acquisition and footprint. Pixel-by-pixel reflectance and registration equivalence remain unmeasured. At OPT-T10, preserve signed Float32 reflectance, record valid-area raw deltas by band, and use three fixed clear B08 windows and existing label landmarks to check the 5 m registration tolerance. Report unsupported or ambiguous registration as blocked. No shift, regridding or relabeling may be used to pass this check. [ESA Collection-1 processing changes](https://sentiwiki.copernicus.eu/__attachments/1673423/OMPC.CS.APR.005%20-%20S2%20MSI%20Annual%20Performance%20Report%202024%20-%201.1.pdf#page=30)
4. **Separate archived reflectance from the Nano input.** Keep `harmonizeValues=false` and retain the signed provider values for comparison. Propose `10,000 × max(rho, 0)` as the DN-equivalent model input for valid pixels to match the unsigned reference representation. Report the valid negative fraction and preserve all raw values. Sentinel Hub supplies physical reflectance, so applying the original product's BOA add-offset again would double-correct it. This conversion establishes consistent units for the pinned normalizer. It cannot remove processing-version differences. [Sentinel Hub L2A units and harmonization](https://docs.sentinel-hub.com/api/latest/data/sentinel-2-l2a/#harmonize-values)

These are changes to the draft compatibility protocol only. The diagnostic exclusion, 5 m registration tolerance, already approved budgets, class criteria, operational review and later gates remain in force.

## Selected-asset rights and model inputs

| Selected material | Record for the proposed run |
| --- | --- |
| CloudSEN12+ high label and paired L2A TIFF | Use under the pinned publisher's CC0 declaration for this local academic comparison. Cite CloudSEN12+ and retain its Copernicus underlying-data provenance. [Pinned publisher card](https://huggingface.co/datasets/tacofoundation/cloudsen12/blob/f9490f7de11b4f387f72ef800e73ccbb754711de/README.md) |
| Exact Copernicus Sentinel-2 L2A product | The Sentinel data notice covers lawful local use and adaptation. If adapted Sentinel data is shared in evidence, carry the notice “Contains modified Copernicus Sentinel data [2019]” and identify Sentinel Hub processing where used. CDSE account terms and remaining quotas apply separately. No account quota was queried during discovery. [Sentinel legal notice](https://cds.climate.copernicus.eu/licences/ec-sentinel) · [CDSE terms](https://dataspace.copernicus.eu/terms-and-conditions) · [Sentinel Hub terms](https://www.sentinel-hub.com/tou/) |
| Ai2 Nano and code | Use the hash-pinned Nano `e1f693ae2a7d5b57871a978e9d09e22d05206747` for civilian academic cloud/obscuration QA within its artifact terms. Keep weights and derivatives local. The runtime package `olmoearth-pretrain-minimal==0.1.5` is separate Apache-licensed code. Use the existing RFI hash lock as the candidate runtime closure, with verification of the available artifacts and environment at execution preflight. [Nano artifact license](https://huggingface.co/allenai/OlmoEarth-v1_2-Nano/raw/e1f693ae2a7d5b57871a978e9d09e22d05206747/LICENSE.txt) · [Pinned package](https://pypi.org/project/olmoearth-pretrain-minimal/0.1.5/) · [Runtime lock](../../../experiments/ml-data-quality/requirements.lock) |

The proposed tensor is Float32 `[1,256,256,1,12]`, with the pinned optical band order, the v1.2 normalizer and timestamp `[[[7,11,2019]]]` where the month is zero based. Use the pinned `MaskValue` contract with one bandset, mask missing pixels and incomplete 8 × 8 tokens, and keep unavailable pixels explicit in the result. Run frozen CPU inference with `patch_size=8` and `input_res=10`, preserving a 32 × 32 spatial token grid with 128 features per token. These are the specified inputs and expected output. Real checkpoint execution and token validity remain OPT-T10 checks. [Pinned package input example](https://pypi.org/project/olmoearth-pretrain-minimal/0.1.5/) · [Timestamp and mask source](https://github.com/allenai/olmoearth_pretrain_minimal/blob/0788576670793a0a43c15f7e608b1afb60750f10/olmoearth_pretrain_minimal/olmoearth_pretrain_v1/utils/datatypes.py)
