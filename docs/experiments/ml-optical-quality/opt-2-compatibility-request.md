# OPT-2 — Proposed bounded Sentinel-2 L2A compatibility request

**Owner review · OPT-T10 blocked and unrun · 12 December 2026**

This proposal fixes the call sequence, request body, output, caps and checks for the single non-scoring check in [OPT-AC-10](specs.md#5-acceptance-scenarios-givenwhenthen). The [bounded sample probe](cloudsen12-sample-access.md) verified the p509 reference, labels and crop geometry. The exact original Copernicus L2A identity, processing baseline, verified sensing instant and Process scene path remain unbound. The owner must review the completed bindings and explicitly approve the request before any live exchange.

## Verified reference and pending bindings

| Binding | Evidence and release condition |
| --- | --- |
| Independent labels | CloudSEN12+ repository revision `f9490f7de11b4f387f72ef800e73ccbb754711de`, L2A shard `0005`, dense high p509 sample `ROI_05715__20191207T100411_20191207T101429_T31NFH`. Human label SHA-256 `06bc3f7902cac51370808e6045cb438ae929a5e2dcc7f0f1ba30b54d9d30574b`. This diagnostic acquisition, `S2A / 2019-12-07 / R122`, and its aliases are excluded from training, validation and held-out evaluation. |
| Product | The recorded parent is `S2A_MSIL1C_20191207T100411_N0208_R122_T31NFH_20191207T110231`. The two inner objects and outer STAC record give `2019-12-07T10:19:00Z`. Preserve the parent filename time, patch key time and STAC timestamp separately. Before execution, verify the original L2A identifier, the exact sensing instant, baseline, tile footprint and a trusted Sentinel Hub scene path or ID linking to that product. Treat `T31NFH`, Sentinel-2A and 7 December 2019 as provenance constraints. Do not construct an L2A ID by replacing the level in the parent filename. |
| Grid | The first 256 × 256 pixels of the verified unpadded reference in EPSG:32631, 10 m per pixel, upper-left edge `(641040, 737040)`. Projected bounding box `[641040, 734480, 643600, 737040]`. The WGS84 envelope below rounds outward. Both local TIFFs match this grid. Verify that the exact L2A product covers the entire crop before Process. |
| Resources and rights | The owner accepted the [read-only storage preflight](logbook.md#storage-preflight-rerun--12-december-2026). Recheck headroom and the per-asset peak inventory before execution. Confirm selected-asset rights, immutable model/dependency revisions, signed reflectance handling and provider quota. The sample probe approval covered TACO sample access only. |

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

Render the Catalog JSON with `FROM`/`TO` set to the verified original L2A sensing time ±1 second, clipped to 7 December 2019 UTC. The parent filename and STAC times alone do not set that window. `limit` stays one. Require exactly one result, no continuation, full approved crop coverage and a verified mapping to the already pinned Process tile identity. Do not select any alternative.

```json
{
  "collections": ["sentinel-2-l2a"],
  "bbox": [4.27589787, 6.64306880, 4.29911339, 6.66628123],
  "datetime": "FROM/TO",
  "limit": 1
}
```

Render the Process JSON with the same verified narrow `FROM`/`TO` and the Evalscript below serialized as one JSON string. The projected bounds and EPSG code are fixed by the verified reference. Interpolate `TILE_DATA_PATH` with the exact matched documented scene path, serialized as a JavaScript string. If only a verified `shId` is available, submit the corresponding exact equality filter for review before execution.

```json
{
  "input": {
    "bounds": {
      "bbox": [641040, 734480, 643600, 737040],
      "properties": {"crs": "http://www.opengis.net/def/crs/EPSG/0/32631"}
    },
    "data": [{
      "type": "sentinel-2-l2a",
      "dataFilter": {"timeRange": {"from": "FROM", "to": "TO"}},
      "processing": {"upsampling": "NEAREST", "downsampling": "NEAREST", "harmonizeValues": false}
    }]
  },
  "output": {
    "width": 256,
    "height": 256,
    "responses": [
      {"identifier": "reflectance", "format": {"type": "image/tiff"}},
      {"identifier": "qa", "format": {"type": "image/tiff"}},
      {"identifier": "userdata", "format": {"type": "application/json"}}
    ]
  },
  "evalscript": "SERIALIZED_EVALSCRIPT"
}
```

```javascript
//VERSION=3
const BANDS = ["B01", "B02", "B03", "B04", "B05", "B06", "B07",
               "B08", "B8A", "B09", "B11", "B12"];
const EXPECTED_PATH = "TILE_DATA_PATH";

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
  const tiles = collections.scenes.tiles.filter(tile => tile.dataPath === EXPECTED_PATH);
  collections.scenes.tiles = tiles.length === 1 ? tiles : [];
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
    tiles: scenes.tiles.map(tile => ({path: tile.dataPath, shId: tile.shId, date: tile.date}))
  };
}
```

The payload serializes reflectance in wire order. Reorder to the pinned Nano's twelve bands using one-based wire indices `[2, 3, 4, 8, 5, 6, 7, 9, 11, 12, 1, 10]`. The documented L2A product excludes B10 and publishes B09 at 60 m and SCL/CLD at 20 m. Nearest-neighbour reprojection to the 10 m output conveys no new spatial detail. Keep provider Float32 values in physical reflectance on disk. At the model boundary, the candidate conversion is one multiplication by 10,000 before the v0.1.5 DN-scale normalizer. The selected sample verified the arithmetic on its published scale, including B02 DN 480 → reflectance 0.048 → normalized 0.4046708051. Confirm the provider's units, signed-value/harmonization treatment and masked pixels during the compatibility check. [Catalog API](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Catalog.html) · [L2A bands and units](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html#available-bands-and-data) · [Evalscript metadata and scene functions](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Evalscript/Functions.html)

## Acceptance and stop conditions for the later check

- Accept only regular `reflectance.tif`, `qa.tif` and `userdata.json` members with no duplicates, paths or links. Validate the byte cap before extraction. Expected pixel payload is **3,342,336 bytes** before container and GeoTIFF overhead. Require correct dimensions, CRS, affine, dtype and raster band counts. Require one metadata tile matching the approved product, UTC time and prebound path or ID. Reject a mismatch, a mixed acquisition, a fully invalid mask, undeclared layer metadata or invalid values.
- Check every fixed registration landmark before inspecting predictions. Proposed registration tolerance is half a reference pixel (5 m) with no unexplained systematic offset. Use categorical nearest-neighbour mapping for labels and SCL, and the declared nearest-neighbour CLD mapping for this compatibility proposal. Compare valid footprints, masks and alignment numerically and visually. Confirm mask semantics and record any absent/invalid layer. Record that the reference's last three rows and columns are zero-filled padding. The proposed crop lies entirely within its data footprint. Keep source padding and any model padding separate.
- Verify finite, shape-correct spatial output on one approved crop with the pinned frozen encoder and a deterministic shape-check head. Propose repeatability checks of `atol=1e-6` and `rtol=1e-5` for repeated finite numerical output in the same environment, with exact agreement for deterministic fixture masks. Confirm tolerances at request approval. Record resource observations and artifacts as sanitized provenance and hashes. The result is compatibility evidence without fitting or an accuracy claim.
- Stop on missing approval, rights, reference, exact product linkage, bounded access, resource headroom, declared grid or safe provider output. Do not widen the date range, crop, data access, request count or byte cap. Carry the compatibility evidence to owner review before deciding the provisional operating limits or authorizing any cohort acquisition, fitting or held-out evaluation.
