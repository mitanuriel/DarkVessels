# OPT-2 — Proposed bounded Sentinel-2 L2A compatibility request

**Owner review · OPT-T10 blocked and unrun · 12 December 2026**

This is the proposed wire contract for the single non-scoring check in [OPT-AC-10](specs.md#5-acceptance-scenarios-givenwhenthen). The proposal fixes the call sequence, request body, output, caps and checks. It is missing a verified CloudSEN12+ high-label sample, the exact L2A product and source path, sensing time and numeric crop coordinates. Those values must come from the same pinned reference. The rendered request requires a separate owner decision after those values and the preflight blockers are resolved. No sample or match is inferred from a documentation example.

## Bind the reference before any request

| Binding | Required evidence |
| --- | --- |
| Independent labels | Pinned CloudSEN12+ L2A release and `high` patch ID, source label and manifest hashes, original unpadded affine/CRS and footprint, and three fixed numerical/visual registration landmarks on the source reference. Reserve the entire acquisition as non-scoring and exclude it from the development floors and MARIDA. |
| Product | Exact original L2A identifier, spacecraft, sensing timestamp in UTC, processing baseline, tile, trusted Sentinel Hub tile identity `dataPath` or `shId` and evidence linking it to the original. Catalog metadata must confirm exactly that product and footprint. |
| Grid | The first 256 × 256 native 10 m reference pixels anchored at the approved crop upper-left edge, fully within the independently labelled unpadded footprint and within one product tile. Record numeric projected metres `[west, north-2560, west+2560, north]`, native projected EPSG code and its WGS84 bounding envelope. If the required bands or independently registered reference cannot be represented on this grid, return for review. |
| Resources and rights | Pass the [preflight](logbook.md#host-artifacts-and-bounded-support) on the intended volume. Record scope-specific artifact rights, immutable revisions, exact Nano band/transform requirements, projected allocations and available provider quota. |

## Fixed request envelope

| Step | Request and limits |
| --- | --- |
| Token | If needed, one form-encoded client-credentials POST to `https://identity.dataspace.copernicus.eu/auth/realms/CDSE/protocol/openid-connect/token`, up to **65,536 bytes**. Keep secrets and tokens in memory. |
| Catalog | One POST to `https://sh.dataspace.copernicus.eu/catalog/v1/search`, up to **262,144 bytes**, with the binding below. Stop if it fails to identify the exact expected item or establish the exact product and footprint match. Keep pagination disabled. |
| Process | One POST to `https://sh.dataspace.copernicus.eu/process/v1`, content type `application/json`, accept `application/x-tar`, up to **4,194,304 bytes**. Submit only after the one exact Catalog match. |
| Whole sequence | **60 seconds** monotonic wall time including authentication, at most **3 outbound attempts** including the token, no redirects and zero automatic retries. Bound each I/O wait to the lesser of 18 seconds and remaining sequence time. Reserve **4,521,984 bytes** of aggregate response capacity. Refuse oversize or unbounded streaming and record the actual attempts and partial bytes. Confirm quota before release. |

Render the Catalog JSON with `WGS84_BBOX` replaced by the four numeric bounds and `FROM`/`TO` set to the exact candidate sensing time ±1 second, clipped to its UTC acquisition day. `limit` stays one. Require exactly one result, no continuation, full approved crop coverage and a verified mapping to the already pinned Process tile identity. Do not select any alternative.

```json
{
  "collections": ["sentinel-2-l2a"],
  "bbox": "WGS84_BBOX",
  "datetime": "FROM/TO",
  "limit": 1
}
```

Render the Process JSON with the four numeric projected bounds, exact EPSG identifier from the independently registered label grid, the same narrow `FROM`/`TO`, and the Evalscript below serialized as one JSON string. Interpolate `TILE_DATA_PATH` with the exact matched documented scene path, serialized as a JavaScript string. If only a verified `shId` is available, submit the corresponding exact equality filter for review before execution.

```json
{
  "input": {
    "bounds": {
      "bbox": "PROJECTED_BBOX",
      "properties": {"crs": "http://www.opengis.net/def/crs/EPSG/0/EPSG_CODE"}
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

The proposed reflectance order is the retrieval order. Verify the encoder's exact accepted order before use. The documented L2A product excludes B10 and publishes B09 at 60 m and SCL/CLD at 20 m. Nearest-neighbour reprojection to the 10 m output conveys no new spatial detail. Use provider reflectance values directly for reflectance scaling, with no second DN conversion. Record the harmonization setting and verify semantics against the pinned model and source. [Catalog API](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Catalog.html) · [L2A bands and units](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html#available-bands-and-data) · [Evalscript metadata and scene functions](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Evalscript/Functions.html)

## Acceptance and stop conditions for the later check

- Accept only regular `reflectance.tif`, `qa.tif` and `userdata.json` members with no duplicates, paths or links. Validate the byte cap before extraction. Expected pixel payload is **3,342,336 bytes** before container and GeoTIFF overhead. Require correct dimensions, CRS, affine, dtype and raster band counts. Require one metadata tile matching the approved product, UTC time and prebound path or ID. Reject a mismatch, a mixed acquisition, a fully invalid mask, undeclared layer metadata or invalid values.
- Check every fixed registration landmark before inspecting predictions. Proposed registration tolerance is half a reference pixel (5 m) with no unexplained systematic offset. Use categorical nearest-neighbour mapping for labels and SCL, and the declared nearest-neighbour CLD mapping for this compatibility proposal. Compare valid footprints, masks and alignment numerically and visually. Confirm mask semantics and record any absent/invalid layer. Document source padding separately from any model input padding.
- Verify finite, shape-correct spatial output on one approved crop with the pinned frozen encoder and a deterministic shape-check head. Propose repeatability checks of `atol=1e-6` and `rtol=1e-5` for repeated finite numerical output in the same environment, with exact agreement for deterministic fixture masks. Confirm tolerances at request approval. Record resource observations and artifacts as sanitized provenance and hashes. The result is compatibility evidence without fitting or an accuracy claim.
- Stop on missing approval, rights, reference, exact product linkage, bounded access, resource headroom, declared grid or safe provider output. Do not widen the date range, crop, data access, request count or byte cap. Carry the compatibility evidence to owner review before deciding the provisional operating limits or authorizing any cohort acquisition, fitting or held-out evaluation.
