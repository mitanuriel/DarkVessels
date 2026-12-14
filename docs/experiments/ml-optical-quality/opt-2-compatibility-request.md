# OPT-2 — Proposed bounded Sentinel-2 L2A compatibility request

**Owner approved · OPT-T10 fresh attempt blocked by an empty provider result · 14 December 2026**

This proposal fixes the call sequence, request body, output, caps and checks for the single non-scoring check in [OPT-AC-10](specs.md#5-acceptance-scenarios-givenwhenthen). The [bounded sample probe](cloudsen12-sample-access.md) verified the p509 reference, labels and crop geometry. The [OData investigation](copernicus-product-discovery.md) verified the same acquisition's N0500 L2A product and full crop coverage. The payload is bound to the exact SAFE product name. The owner approved this bound protocol. After the external storage adaptation, the owner authorized one fresh attempt. Storage and quota passed, and Catalog matched the exact SAFE product. The single Process response had no tile provenance and zero valid pixels. Compatibility measurements beyond the response checks were blocked. [Latest OPT-T10 result](logbook.md#opt-t10-fresh-attempt--14-december-2026)

## Bound reference and product

| Binding | Evidence and release condition |
| --- | --- |
| Independent labels | CloudSEN12+ repository revision `f9490f7de11b4f387f72ef800e73ccbb754711de`, L2A shard `0005`, dense high p509 sample `ROI_05715__20191207T100411_20191207T101429_T31NFH`. Human label SHA-256 `06bc3f7902cac51370808e6045cb438ae929a5e2dcc7f0f1ba30b54d9d30574b`. This diagnostic acquisition, `S2A / 2019-12-07 / R122`, and its aliases are excluded from training, validation and held-out evaluation. |
| Product | Exact L2A product `S2A_MSIL2A_20191207T100411_N0500_R122_T31NFH_20230609T191708.SAFE`, OData ID `ba788b5b-39d5-4970-b656-5361057c7fb4`, baseline `05.00`, Sentinel-2A MSI, tile `T31NFH`, relative orbit 122 and absolute orbit 23285. OData sensing start is `2019-12-07T10:04:11.024000Z`; the datastrip includes `20191207T101429`; the reference footer reports `10:19:00Z`. These are kept as separate provenance fields. |
| Grid | The first 256 × 256 pixels of the verified unpadded reference in EPSG:32631, 10 m per pixel, upper-left edge `(641040, 737040)`. Projected bounding box `[641040, 734480, 643600, 737040]`. The WGS84 envelope below rounds outward. Both local TIFFs match this grid. The OData footprint covers the full crop. Confirm that coverage again in the bounded Sentinel Hub Catalog response before Process. |
| Resources and rights | Keep the 25 GiB reserve and 5 GB experiment peak cap. The preflight snapshot at discovery review was 29,081,567,232 free bytes. An upper allocation of 1,500,000,000 additional bytes for this check, including at most 1.2 GB for the candidate environment, assets and temporaries, leaves 27,581,567,232 bytes (25.69 GiB). The full 5 GB could not be reserved at that snapshot. Confirm the itemized peak against current space, stage only approved hash-checked assets, and confirm the account quota at release. The [selected-asset rights record](copernicus-product-discovery.md#selected-asset-rights-and-model-inputs) applies only to this proposed local academic check. |

Use the following fixed landmarks from the human target. Coordinates are projected pixel centres. Pixels are zero-based in the proposed crop.

| Row, column | Easting, northing | Reference label and boundary |
| --- | --- | --- |
| 98, 105 | 642095, 736055 | Shadow (3), with clear (0) immediately left and above. |
| 133, 124 | 642285, 735705 | Shadow (3), with clear (0) immediately left. |
| 201, 201 | 643055, 735025 | Shadow (3), with thin cloud (2) immediately above. |

## Fixed request envelope

| Step | Request and limits |
| --- | --- |
| Token | If needed, one form-encoded client-credentials POST to `https://identity.dataspace.copernicus.eu/auth/realms/CDSE/protocol/openid-connect/token`, up to **65,536 bytes**. Keep secrets and tokens in memory. |
| Catalog | One POST to `https://sh.dataspace.copernicus.eu/catalog/v1/search`, up to **262,144 bytes**, with the binding below. Stop if it fails to identify the exact expected item or establish the exact product and footprint match. Keep pagination disabled. |
| Process | One POST to `https://sh.dataspace.copernicus.eu/process/v1`, content type `application/json`, accept `application/x-tar`, up to **4,194,304 bytes**. Submit only after the one exact Catalog match. |
| Whole sequence | **60 seconds** monotonic wall time including authentication, at most **3 outbound attempts** including the token, no redirects and zero automatic retries. Bound each I/O wait to the lesser of 18 seconds and remaining sequence time. Reserve **4,521,984 bytes** of aggregate response capacity. Refuse oversize or unbounded streaming and record the actual attempts and partial bytes. Confirm quota before release. |

Use the following Catalog JSON as written. Require one feature from `sentinel-2-l2a` with the exact selected SAFE name (permit an omitted terminal `.SAFE` on the Catalog item ID only), no continuation, full crop coverage and a scene timestamp in the approved interval. The fixed 25-minute window replaces the earlier ±1-second proposal because the Catalog/Process tile timestamp and the OData datatake timestamp may differ. The exact product-name check applies independently of the time filter.

```json
{
  "collections": ["sentinel-2-l2a"],
  "bbox": [4.27589787, 6.64306880, 4.29911339, 6.66628123],
  "datetime": "2019-12-07T10:00:00Z/2019-12-07T10:25:00Z",
  "limit": 1
}
```

Use [opt-2-process-request.json](opt-2-process-request.json) as the exact Process POST body. It contains the same fixed interval and the EPSG:32631 bounds above, with nearest-neighbour sampling and `harmonizeValues=false`. The output stays at 256 × 256 pixels with 12 Float32 reflectance bands, three UInt8 QA layers and JSON provenance. The serialized Evalscript is shown below for review.

```javascript
//VERSION=3
const BANDS = ["B01", "B02", "B03", "B04", "B05", "B06", "B07",
               "B08", "B8A", "B09", "B11", "B12"];
const EXPECTED_PRODUCT = "S2A_MSIL2A_20191207T100411_N0500_R122_T31NFH_20230609T191708.SAFE";

function setup() {
  return {
    input: [{
      bands: BANDS.concat(["SCL", "CLD", "dataMask"]),
      units: BANDS.map(() => "REFLECTANCE").concat(["DN", "PERCENT", "DN"])
    }],
    mosaicking: Mosaicking.TILE,
    output: [
      {id: "reflectance", bands: BANDS.length, sampleType: SampleType.FLOAT32},
      {id: "qa", bands: 3, sampleType: SampleType.UINT8}
    ]
  };
}

function preProcessScenes(collections) {
  const candidates = collections.scenes.tiles || [];
  const matches = candidates.filter(tile => tile.sentinel2ProductId === EXPECTED_PRODUCT);
  collections.scenes.tiles = matches.length === 1 &&
    (matches[0].productId === undefined || matches[0].productId === EXPECTED_PRODUCT)
    ? matches : [];
  return collections;
}

function evaluatePixel(samples) {
  const sample = samples.length === 1 && samples[0].dataMask === 1 ? samples[0] : null;
  return sample
    ? {reflectance: BANDS.map(band => sample[band]), qa: [sample.SCL, sample.CLD, 1]}
    : {reflectance: BANDS.map(() => 0), qa: [0, 0, 0]};
}

function updateOutputMetadata(scenes, inputMetadata, outputMetadata) {
  outputMetadata.userData = {
    serviceVersion: inputMetadata.serviceVersion,
    normalizationFactor: inputMetadata.normalizationFactor,
    tiles: (scenes.tiles || []).map(tile => ({
      sentinel2ProductId: tile.sentinel2ProductId, productId: tile.productId,
      path: tile.dataPath, shId: tile.shId, date: tile.date
    }))
  };
}
```

The payload serializes reflectance in wire order. Reorder to the pinned Nano's twelve bands using one-based wire indices `[2, 3, 4, 8, 5, 6, 7, 9, 11, 12, 1, 10]`. The documented L2A product excludes B10 and publishes B09 at 60 m and SCL/CLD at 20 m. Nearest-neighbour reprojection to the 10 m output conveys no new spatial detail. Keep provider Float32 values in physical reflectance on disk. At the model boundary, the proposed DN-equivalent input is `10,000 × max(rho, 0)` before the v0.1.5 DN-scale normalizer. Preserve signed raw reflectance, record the valid negative fraction, and apply no additional BOA offset or upper clipping. The selected sample verified the arithmetic on its published scale, including B02 DN 480 → reflectance 0.048 → normalized 0.4046708051. Confirm units and mask semantics during the compatibility check. B02, B03, B04 and B08 are native 10 m bands. Coarser spectral and QA layers retain their native spatial limits after resampling. [Catalog API](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Catalog.html) · [L2A bands and units](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html#available-bands-and-data) · [Evalscript metadata and scene functions](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Evalscript/Functions.html)

## Processing-version compatibility check

Compare the cropped CloudSEN12+ references and returned reflectance on the unchanged common grid. In the valid intersection, report per-band valid counts, negative fraction, median signed and p95 absolute reflectance differences before the model transform. Report the native 10 m bands separately from coarser bands. This can reveal scale or processing differences. A nonzero difference alone does not measure misregistration or show a unit error.

Check registration on the three fixed 32 × 32 clear B08 windows with upper-left zero-based `(row, column)` positions `(40,64)`, `(96,168)`, and `(8,8)`. They were selected from the local reference for texture and have a clear three-pixel margin. Use normalized correlation of B08 intensity gradients over integer offsets −3 to +3 pixels in both axes. Inspect the peak and its neighbours for ambiguity and estimate the subpixel shift by local quadratic interpolation around an interior, unique maximum. Record the offsets, peak scores, validity and visual comparison for each window and inspect the three fixed human-label landmarks. Require a supported, consistent registration result within the existing 5 m tolerance. An ambiguous fit, cloud or missing coverage in required windows, a boundary peak, or a systematic offset beyond tolerance blocks registration. The shift estimate is a diagnostic only. Keep the requested grid and labels unchanged.

## Acceptance and stop conditions for the later check

- Accept only regular `reflectance.tif`, `qa.tif` and `userdata.json` members with no duplicates, paths or links. Validate the byte cap before extraction. Expected pixel payload is **3,342,336 bytes** before container and GeoTIFF overhead. Require correct dimensions, CRS, affine, dtype and raster band counts. Require one metadata tile bearing the exact approved `sentinel2ProductId`, with optional `productId` consistent and tile timestamp in the approved interval. Record `dataPath` and `shId` if returned. Record service version and the normalization factor when exposed. Reject a mismatch, a mixed acquisition, a fully invalid mask, undeclared layer metadata or invalid values.
- Check every fixed registration landmark before inspecting predictions. The approved registration tolerance is half a reference pixel (5 m) with no unexplained systematic offset. Use categorical nearest-neighbour mapping for labels and SCL, and the declared nearest-neighbour CLD mapping for this compatibility proposal. Compare valid footprints, masks and alignment numerically and visually. Confirm mask semantics and record any absent/invalid layer. Record that the reference's last three rows and columns are zero-filled padding. The proposed crop lies entirely within its data footprint. Keep source padding and any model padding separate.
- Verify finite, shape-correct spatial output on one approved crop with the [specified pinned Nano inputs](copernicus-product-discovery.md#selected-asset-rights-and-model-inputs), frozen encoder and a deterministic shape-check head. Apply the approved repeatability checks of `atol=1e-6` and `rtol=1e-5` for repeated finite numerical output in the same environment, with exact agreement for deterministic fixture masks. Record resource observations and artifacts as sanitized provenance and hashes. The result is compatibility evidence without fitting or an accuracy claim.
- Stop on missing approval, rights, reference, exact product linkage, bounded access, resource headroom, declared grid or safe provider output. Do not widen the approved date range, crop, data access, request count or byte cap. Carry the compatibility evidence to owner review before deciding the provisional operating limits or authorizing any cohort acquisition, fitting or held-out evaluation.
