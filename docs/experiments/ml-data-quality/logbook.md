# DarkVessels — ML Experiment Logbook

## ML-RUN-2026-12-12-01

**Branch** `feature/ml-data-quality-experiment`  
**Baseline** `99664cc26651c166503651015db831e6e9be34e2`  
**Environment** Apple M1, native arm64 CPython 3.13.11, frozen OlmoEarth v1.2 Nano, CPU, one sample, two PyTorch threads.

The owner asked to proceed through the ML-6 decision autonomously. The experiment used the plan's 5 GB storage ceiling, 25 GiB reserve, 4 GiB memory ceiling and 30-minute per-run timebox. The owner also authorised the bounded CDSE command. Only public data and software were acquired. The two CDSE credentials were read in memory from the existing local Worker User Secrets file. The published evidence uses hashes for the live source and raster. Code, configuration and artifact identities are recorded in the [run manifest](run.json).

### ML-1 · Planning

Completed the [plan](plan.md) and [task backlog](tasks.md). Verified links to all 14 acceptance scenarios. The supplied specification and constitution are archived unchanged as the working baseline.

### ML-2 · Local feasibility

- **Preflight passed.** Recorded the exact checkpoint, dataset and dependency revisions and hashes. The local licence review covered only civilian academic RFI quality assurance. The OpenSAR dataset card lists MIT. Ai2 publishes separate restrictions for the checkpoint and derivatives. Weights and all data stayed outside Git, and no trained derivative was created. [OpenSAR dataset card](https://huggingface.co/datasets/opensar-insight/rfi-detection-dataset) · [Ai2 Artifact License](https://huggingface.co/allenai/OlmoEarth-v1_2-Nano/blob/main/LICENSE.txt)
- **Environment passed.** Installed 34 hash-checked binary wheels into an isolated environment. The wheels totalled 117,380,820 bytes. Conservative peak installation estimate was 1,099,717,199 bytes. `pip check` passed. Free space was 42.72 GiB at preflight and 40.44 GiB at the evidence snapshot. At that snapshot the experiment directory occupied 2.63 GB allocated storage. The install estimate and snapshot are separate observations. A continuous peak-disk measurement was unavailable.
- **Label census passed.** Read 129 validation and 94 test XML annotations and checked matching mask files and PNG signatures. In these files the XML `Scene_ID` repeats the patch identifier. Grouping by original `SARProduct` gives three acquisitions per published split and no shared acquisition identifier across them. Each acquisition had both classes. This establishes file-level pairing and class support. Pixel-level alignment between masks and the GRD imagery remains unverified. [OpenSAR labeling reference](https://opensarinsightweb.web.uah.es/rfi_detection.html)
- **OpenSAR numerical input blocked.** The 1,806,420,497-byte validation archive transferred in 45.33 seconds. Inspected both polarizations for development patches 180 (positive) and 219 (negative). The four TIFFs are unsigned 16-bit. They have no CRS or georeferencing, unit, declared no-data value or band calibration tags. Default scale and offset values and TIFF print-resolution tags establish no radiometric conversion or ground pixel spacing. An attempt to add a third pair reached the stream scan limit and stopped. The inspected pairs were excluded from encoder input. The public dataset description did not resolve the missing conversion or mask alignment. [OpenSAR dataset organization](https://huggingface.co/datasets/opensar-insight/rfi-detection-dataset)
- **Synthetic checkpoint check passed.** The local pinned encoder returned two finite 128-value embeddings with zero maximum absolute difference on the same masked numerical fixture. The fixture retained 2,240 pixels out of 2,268 valid pixels after excluding incomplete tokens. Timings and peak RSS are in the manifest. The same test first exposed an extra singleton band-set dimension. The corrected pooling explicitly verifies one band set and averages only valid tokens.
- **Offline quality checks passed.** Twelve tests covered annotation/provenance, invalid inputs, numerical conversion and masks, scene leakage, metrics, assessment failures, resource refusal and the numerical provider contract. The two raster contract tests were run red before implementation and green afterward.

### ML-3 · Training and ML quality assurance

**Blocked, predictive result inconclusive.** Labels show a potential scene-grouped split of the accessible validation and test archives. The official training imagery archive is listed at 11 GB and was outside the transfer allowance. A split assembled from the two smaller archives would still need calibrated inputs and documented pixel-mask alignment. No held-out imagery was fetched and no classifier, threshold, baseline score or accuracy result was produced. [OpenSAR training archive](https://huggingface.co/datasets/opensar-insight/rfi-detection-dataset/tree/main/train)

### ML-4 · Copernicus numerical compatibility

**Passed for one acquisition.** The bounded request used the existing catalogue AOI and returned one Sentinel-1 GRD acquisition on 8 October 2024. The one Process response matched that acquisition and carried a 48 × 48 GeoTIFF at 10 m in EPSG:32632. It provided float32 VV/VH linear power (`GAMMA0_ELLIPSOID`, orthorectified) and an explicit mask. All 2,304 pixels were valid. The 21,504-byte archive took 0.99 seconds across OAuth, catalogue and Process calls. After preprocessing, two encoder passes took 4.51 ms and 2.28 ms and returned equal 128-value embeddings. Total process CPU time was 1.72 seconds and peak RSS was about 326 MiB. The outcome for RFI assessment was `assessment_unavailable` because no classifier had been validated. [Copernicus Sentinel-1 GRD documentation](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html)

The first launch stopped on a leading byte-order mark in the local secrets file before making a request. Reading UTF-8 with BOM support resolved it. The successful run used one OAuth exchange, one catalogue lookup and one numerical Process response. Raw provider identifiers, credentials, raster bytes and embeddings are absent from this log and the manifest.

### ML-6 · Integration decision

**Continue separately.** The run establishes bounded inference and technical compatibility on one live Copernicus sample. It cannot establish RFI detection quality, representative performance or deployment overhead. Reopen training when there is a bounded labelled dataset with traceable calibration, ground spacing and aligned validity and RFI masks. ClearSAR RGB remains a separate fallback requiring review.

The tracked core baseline was preserved. Offline core tests using existing Release binaries reported 513 passed and 82 skipped across the Domain, Infrastructure and Web suites. The initial sandboxed test runner could not bind loopback. The approved loopback run passed with live tests disabled and no restore. PostGIS and live paths were outside this default regression. ML-5 stays deferred.

### Reproduction

From the experiment code directory, use the isolated Python environment and the artifacts pinned in [run.json](run.json):

```sh
python -B -m unittest -v
python -B audit_inputs.py <isolated-artifact-directory>
```

The dependency closure is in [requirements.lock](../../../experiments/ml-data-quality/requirements.lock). Run `copernicus_probe.py <isolated-artifact-directory>` only for an explicitly authorised bounded live check. The local probe loads the pinned checkpoint by path, groups provenance before preprocessing, and repeats embeddings with `atol=1e-6` and `rtol=1e-5`.

## ML-RUN-2026-12-12-02 — Calibrated OpenSAR pilot

The owner authorised a rebuild of one positive and one negative development patch, with ML-3 training conditional on a successful label and visibility check. Used OpenSAR patches 180 and 219 from one acquisition on 20 March 2020. Requested calibrated orthorectified 10 m float32 VV/VH and the provider data mask in UTM zone 32N. The Process API supplied the cloud-optimised version of the mapped GRD product. The initial strict match refused the different suffix. Public catalogue records confirmed identical acquisition times and geographic footprints for the exact original/COG pair. Only that verified alias was accepted. [Copernicus GRD options](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html) · [COG product documentation](https://documentation.dataspace.copernicus.eu/Data/Others/Sentinel1_COG.html)

| Patch | Crop dimensions | Pixels covered by provider inside footprint | Pixels with positive paired power | Complete 8 × 8 encoder tokens |
| --- | ---: | ---: | ---: | ---: |
| 180 · positive | 840 × 1,915 | 1,066,273 | 533,856 (50.1%) | 0 |
| 219 · negative | 778 × 1,912 | 954,108 | 628,797 (65.9%) | 0 |

The four-corner mask fits had maximum corner residuals of 1.66 m and 3.73 m. These are geometric fit residuals. The positive mask retained 26,430 covered pixels and the negative mask remained empty. The positive crop showed a broad VH brightness gradient that extended past the labelled area. Adjacent unmarked areas also brightened, and no distinct corresponding artifact was confirmed in VV. Visual agreement with the positive RFI label is therefore inconclusive.

VH returned zero linear power at about 50% and 34% of the two covered footprints. Under the existing encoder contract, dB conversion requires positive power and an 8 × 8 token requires paired valid pixels throughout. Both crops had zero usable tokens, including zero of the 424 fully covered tokens that touched the positive mask. The check did not establish the cause of the zero values. No replacement floor, band substitution, or label reinterpretation was applied.

**Decision — ML-3 remains blocked.** No classifier was trained and no held-out test imagery was requested. The accepted responses totalled 12,851,712 bytes. Three diagnostic responses were discarded while resolving product identity and data handling. The isolated run directory occupied about 2.65 GB at the evidence snapshot, below the 5 GB budget. The repository excludes the downloaded rasters and PNG masks. All 14 offline experiment tests passed. [Pilot manifest](calibrated-pilot.json)

## ML-RUN-2026-12-12-03 — VH zero-power audit

The audit reused only the two hash-verified development rasters. Copernicus confirms that thermal-noise subtraction clips negative results to exactly zero, even inside valid `dataMask` coverage. The service applies thermal denoising with no switch to turn it off. ESA documents the effect over weakly reflecting water, especially in cross-polarisation. The covered VH samples in the two pilot crops had exact zeros, with no negative values. [Copernicus service response](https://forum.dataspace.copernicus.eu/t/sentinel-1-grd-process-api-sub-noise-water-pixels-returned-as-exactly-0-0-with-datamask-1/5341/3) · [ESA GRD masking note](https://sentinels.copernicus.eu/documents/247904/2142675/Sentinel-1-masking-no-value-pixels-grd-products-note#page=13)

Compared three development input rules on the frozen Nano checkpoint. The two masking variants kept only complete paired positive-power tokens, at 4 × 4 and 2 × 2 pixels on the original 10 m grid. The third used Ai2's reference power floor of `1e-10` (−100 dB) on covered pixels and retained separate coverage and censoring counts. The floor is a numerical convention. The pinned Nano configuration lists band dropout for Sentinel-2 and Landsat, so the audit did not assume that filling missing VH with a normalised zero was valid. [Ai2 reference conversion](https://github.com/allenai/olmoearth_pretrain/blob/f9dd30abc09b0b8c3bfddc44005a6f79df100804/olmoearth_pretrain/data/utils.py#L65-L79) · [Nano configuration](https://huggingface.co/allenai/OlmoEarth-v1_2-Nano/blob/main/config.json)

| Patch | Covered VH zeros | Paired 4 × 4 tokens | Paired 2 × 2 tokens | Paired 2 × 2 tokens touching RFI mask |
| --- | ---: | ---: | ---: | ---: |
| 180 · positive | 49.9% | 537 | 53,681 of 265,871 | 1,923 of 6,633 |
| 219 · negative | 34.1% | 1,463 | 78,949 of 237,854 | — |

With 2 × 2 masking, both crops yielded finite 128-value pooled embeddings with zero maximum absolute difference on repeat. Masked tokens contribute no input to attention or the pooled result. The floor also produced finite embeddings, but cosine similarity against the masked embeddings was 0.664 and 0.788 for the positive and negative patches. The comparison reflects both the floor and the changed population of tokens. Since retention varies between crops, carry coverage and censoring as QA measurements and check whether they correlate with labels before any transfer-learning evaluation.

The positive region's VH 90th percentile was 0.00306 linear power. Adjacent unmarked areas ranged from 0.00201 to 0.00418. This remains inconclusive evidence of a distinct visible artifact. **Numerical input is feasible with paired 2 × 2 masking on these two crops. ML-3 training remains blocked on label validity after processing.** No held-out imagery or labels were read in this run.

The audit took 59.6 seconds with peak process RSS of approximately 503 MiB. The allocated storage snapshots before and after rounded to 2.65 GB, below the 5 GB budget. All 16 offline tests passed. The audit can be repeated locally with `python -B audit_vh_zeros.py <isolated-artifact-directory>`. [Machine-readable evidence](vh-zero-audit.json)

## ML-RUN-2026-12-12-04 — Alternate positive development patch

The owner requested one additional positive development patch. Selected patch 600 using the highest share of marked pixels in the central 90% of the native mask among 41 positive labels from the two other development acquisitions. This choice used existing annotations before any imagery request. The scene-map row identifies the 19 December 2020 acquisition in southern China, over inland terrain. The Copernicus catalogue confirmed that the returned COG and mapped original GRD had identical acquisition times and footprints. [OpenSAR scene mapping](https://raw.githubusercontent.com/ESA-PhiLab/OpenSARInsight/192ded687391b536180af29d59c07ace9cb0344f/backend/dataset_generation_scripts/RFI_dataset_generation/scene_mapping.csv) · [OpenSAR scene locations](https://opensarinsightweb.web.uah.es/rfi_detection.html)

One Process response produced a calibrated 839 × 1,921 crop at 10 m in EPSG:32648, with the same gamma-nought ellipsoid and orthorectification settings as the previous pilot. Of 44,377 fully covered 2 × 2 tokens touching the projected RFI annotation, 44,371 survived paired VV/VH masking (99.99%). The same development crop produced two identical 128-value pooled embeddings. [Copernicus GRD options](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html)

**Visibility remains inconclusive.** The side-by-side previews looked essentially unchanged after masking. Bright terrain extended beyond the outlines. With a 100 m neighbourhood on either side of each annotation boundary, the masked VH 90th-percentile contrast was −0.23 dB in the larger component and +0.72 dB in the smaller one. The VV contrasts were −0.47 dB and +0.84 dB respectively. The sign reversal and terrain texture did not support a clear interference feature across the labelled area. This single check provides insufficient evidence to clear the training gate.

The response was 7,002,112 bytes. The local run directory measured about 2.68 GB, below the 5 GB cap. All 16 offline tests passed. ML-3 training did not start, and the test scenes remained unopened. [Patch 600 manifest](alternate-positive-600.json)

## ML-RUN-2026-12-12-05 — Open-water positive patch

The owner confirmed that this is a maritime RFI experiment and that the imagery should cover open water or the water side of the coastline. Screened 25 unused positive development patches from the known North Sea acquisition. Each selected footprint avoided mapped land in the Natural Earth land polygons. Ranked candidates by the strongest raw SLC band median contrast between the OpenSAR annotation and its immediate surroundings. Patch 201 ranked first with a +5.37 dB VH median contrast. The screening used cached development data. [Natural Earth land polygons](https://www.naturalearthdata.com/downloads/10m-physical-vectors/10m-land/) · [OpenSAR labelling method](https://github.com/ESA-PhiLab/OpenSARInsight/blob/192ded687391b536180af29d59c07ace9cb0344f/backend/dataset_generation_scripts/RFI_dataset_generation/main.py#L75-L87)

**Visibility passed for this example.** The original VH image shows a bright, striped band. That band remains recognisable in the calibrated North Sea crop and after paired 2 × 2 masking, with some neighbouring areas inside the annotation appearing weaker. In the calibrated crop the annotated VH region's median was 2.84 dB above its immediate surroundings. In the paired subset the gap was 6.30 dB. The masking step changes which pixels contribute to the median. Of 103,728 covered tiles touching the annotation, 60,526 remained (58.35%). Two passes returned identical 128-value embeddings. [Patch 201 manifest](offshore-positive-201.json)

**ML-3 still needs independent maritime data.** The 129 published validation labels used as development data contained 45 water-only patches (26 positive and 19 negative), all from the same North Sea acquisition. Five additional footprints intersected land in that acquisition. The other two development acquisitions contained 79 land-intersecting patches and zero water-only patches. Training on this water-only set would leave no independent maritime validation acquisition. The held-out test scenes and their labels were unopened.

The one calibrated response was 6,858,240 bytes. The run directory measured about 2.74 GB after the audit, below the 5 GB budget. All 18 offline tests passed. No classifier training or integration took place.

## ML-RUN-2026-12-12-06 — Maritime label inventory

Checked 824 published OpenSAR training labels and 129 published validation labels. Screened each four-corner footprint against Natural Earth 1:10m land and ocean polygons on a 0.001° grid. A candidate had to be covered by mapped ocean and avoid cells touched by mapped land across the footprint. This is a conservative screen at map scale. Fine coastline and provider mask alignment still need review on the calibrated crops. Grouped patches by spacecraft and absolute orbit so different slices or product aliases from the same pass stay together. The check used the three already recorded holdout pass keys and opened no test archive. [OpenSAR dataset](https://huggingface.co/datasets/opensar-insight/rfi-detection-dataset) · [Natural Earth land](https://www.naturalearthdata.com/downloads/10m-physical-vectors/10m-land/) · [Natural Earth ocean](https://www.naturalearthdata.com/downloads/10m-physical-vectors/10m-ocean/)

The published training labels added **451 water-only candidates from 12 passes**, with 246 positives and 205 patches with no RFI annotated. All 451 binary masks agreed with their XML label. At 10 m, 20 positive patches on the 15 January 2020 North Sea pass exceeded the current crop dimensions or pixel cap. Excluding them leaves **431 candidates**, 226 positive and 205 negative. Each of the 12 passes retains both classes. The 45 water-only patches from the known 20 March 2020 North Sea development pass also passed the mask and crop-size checks. They remain development data, with three crops already used for pilot diagnostics. [Pass and patch inventory](maritime-development-inventory.json)

The OpenSAR scene map matched each of the 12 new marine SLC scenes to a dual-polarisation GRD original. Public Copernicus catalogue queries returned those 12 originals online and found one online cloud-optimised alias for each with exactly matching acquisition times and a matching footprint. The original North Sea development pass also passed the same catalogue check. Online catalogue metadata establishes product availability. The actual Process response, calibrated mask alignment, visible RFI and valid paired tokens still need checks on the new crops. [OpenSAR scene map](https://github.com/ESA-PhiLab/OpenSARInsight/blob/192ded687391b536180af29d59c07ace9cb0344f/backend/dataset_generation_scripts/RFI_dataset_generation/scene_mapping.csv) · [Copernicus query by name](https://documentation.dataspace.copernicus.eu/APIs/OData.html#query-by-name)

| Proposed first calibration checks | Pass | Crop-size-eligible positive / negative labels | Positive / negative patch IDs |
| --- | --- | ---: | --- |
| North Sea off Denmark · 9 Dec 2020 | `035612` | 20 / 20 | `639` / `662` |
| Baltic Sea · 27 Jun 2021 | `038521` | 43 / 36 | `785` / `850` |
| Atlantic off Ireland · 19 Jan 2020 | `030873` | 12 / 5 | `87` / `166` |

The three pairs are a development QA shortlist. Within each pass, the positive has the largest marked mask fraction among eligible patches and the negative has the smallest 10 m request grid. Positive mask size was chosen for inspection and establishes no interference strength. Rebuild the six crops individually, verify provenance and mask alignment, check visibility and 2 × 2 retention, then choose separate training and validation passes from the qualified candidates. A pass used to choose preprocessing can support development. The three original test passes stay sealed until the evaluation protocol is frozen.

The downloaded training-label archive, map and coastline inputs totalled about 10.63 MB. Allocated storage ended near **2.75 GB** against the 5 GB cap. This check requested public catalogue metadata and acquired zero radar imagery bytes. Reserving 32 MiB for each of the six crops and 64 MiB for in-flight work puts the proposed calibration batch below 3.03 GB on the observed footprint. Recheck the storage guard before each request. All 21 offline tests passed. The updated [checkpoints](evidence-index.md#progress-checkpoints) record ML-2 complete for the proof of concept and ML-3 partially blocked pending calibrated multi-pass QA. The existing ML-6 decision is to continue separately.

Run the local inventory with `python -B maritime_inventory.py <isolated-artifact-directory>` from the experiment code directory. The [manifest](maritime-development-inventory.json) pins the inputs and records the public catalogue queries.

## ML-RUN-2026-12-12-07 — Six-patch calibration check

Rebuilt the six shortlisted OpenSAR development footprints. Copernicus returned 10 m orthorectified gamma-nought ellipsoid VV/VH linear power and a coverage mask on the requested UTM grids. All six crops passed product provenance, grid and mask-projection checks. The four-corner fit residuals ranged from 1.33 to 3.86 m. Every crop retained complete paired 2 × 2 tiles. The three negative annotations stayed empty after projection. [Copernicus GRD processing options](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html) · [Per-patch results](maritime-shortlist-rebuild.json)

The provider initially returned processing edition `EFC0_COG` for the two Irish crops, and the original exact-footprint allowlist rejected it. Changing mosaic order returned the same edition. Filtering by the original and its exact-footprint COG returned no tiles. The catalogue established that `EFC0_COG` corresponds to a reprocessed GRD of the same acquisition, with identical start and stop times to the OpenSAR-mapped original and a maximum corresponding footprint corner displacement of 1.81 m in UTM zone 29N. The rerun explicitly checked and allowed that edition. Spatial agreement of the interference label was assessed separately on the returned pixels. [Irish edition provenance](ireland-product-provenance.json) · [Copernicus scene filtering](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Evalscript/Functions.html#preprocessscenes-function-optional)

| Development pass | Patches with / without RFI annotated | Positive crop coverage | Visible feature after masking |
| --- | --- | ---: | --- |
| North Sea off Denmark | `639` / `662` | 100% | Pass for patch-level visibility. A bright VH streak remains within the northern marked region. The southern marked region has weak support. |
| Baltic Sea | `785` / `850` | 51.4% | Visible with partial coverage. VV and VH streaks persist, including beyond parts of the mask. Only 52.9% of the marked pixels have provider coverage. |
| Atlantic off Ireland | `87` / `166` | 100% | Label agreement inconclusive. The narrow VH stripe persists mostly along or above the top edge of the mask. The marked VH median was 1.43 dB below nearby unmarked pixels after masking. |

The Baltic coverage gap follows the selected GRD product edge. The catalogue footprint contains 474,214 of the 919,638 pixels in patch 785's footprint, and all 473,096 provider-valid pixels fall inside it. The label outside the product footprint could not be assessed. For patch 639, 25,060 of the 99,765 covered tiles touching the mask survived paired masking. Its marked VH median was 1.47 dB above nearby unmarked pixels after masking. The numerical contrast uses unmarked pixels within 100 m of the annotation and excludes zero power. It supports the visual review, which also considers spatial shape and position.

**ML-3 remains partially blocked.** The rebuild and numerical input checks passed. The six-patch shortlist failed to establish dependable positive label agreement across the development passes. The training split, classifier fit and held-out evaluation remain pending. The three test passes stayed held out, with no test label or imagery reads. The existing ML-6 decision is to continue the isolated experiment.

The six accepted responses totalled 35,841,024 bytes. Allocated storage grew from 2.75 GB to 2.79 GB, within the 5 GB budget. The maximum initial reservation plus measured allocation was 3.02 GB. Four diagnostic responses were discarded, with a 32 MiB cap per request. All 22 offline tests passed. Git tracks the code, numeric results and provenance. Radar crops and PNG previews are local experiment artifacts.

Reproduce the check from the experiment code directory with `python -B rebuild_shortlist.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-development-inventory.json ../../docs/experiments/ml-data-quality/ireland-product-provenance.json`. The preview sheets show VV above VH. Each row shows calibrated backscatter, paired 2 × 2 masking, and the mask outline over the paired result from left to right.

## ML-RUN-2026-12-12-08 — Replacement positive check

Screened the remaining eligible water-only positive annotations on the Baltic and Irish development passes. The previously verified catalogue footprints fully covered 37 of 42 Baltic candidates and all 11 Irish candidates on the requested 10 m grid. Ranked within each pass by the annotated fraction of the source mask to prioritize visual inspection. Rebuilt the four highest-ranked Baltic candidates and all 11 Irish candidates, using the same product and calibration settings as the previous check. All 15 rebuilt footprints had 100% provider coverage and retained paired 2 × 2 tiles touching the annotation. [Candidate ranks, catalogue footprint and per-patch results](maritime-replacement-check.json)

**Baltic passed.** Replaced patch 785 with patch 792 for the development shortlist. Bright stripes remain within the main marked region in VV and VH after masking. Its lower marked portions show weaker evidence. Masking retained 26,174 of the 75,779 covered tiles touching the annotation (34.5%). The marked VH median was 0.95 dB above nearby unmarked pixels. Patches 758 and 759 also had clear stripes overlapping their main marked regions. Patch 799 retained a bright feature near the edge of one component, with sparse paired pixels and weaker agreement in the second.

**Ireland remains blocked on label agreement.** In the clearer previews, the bright VH stripe persists along or just outside the upper boundary of the marked band. The weaker previews lack a distinct in-mask match. Across all 11 replacements the marked VH median was 0.18 to 1.87 dB below nearby unmarked pixels after masking. The numerical contrast uses unmarked pixels within 100 m of the annotation. Full coverage rules out a clipped radar footprint as the explanation for the mismatch on these candidates. Their labels were preserved as supplied.

**ML-3 remains partially blocked.** The owner made continuation conditional on qualifying replacements for both passes. The final training split, classifier fit and held-out evaluation remain pending. No test labels or imagery were opened. The existing ML-6 decision to continue separately stands.

The 15 accepted responses totalled 112,739,840 bytes. Allocated storage grew from 2.79 GB to 2.92 GB. The largest preflight reservation plus observed allocation was below 3.43 GB against the 5 GB budget. The second batch reused eight hash-validated crops and acquired seven more. All 23 offline tests passed. Code and measurements are versioned on the isolated experiment branch. Raster data and previews are local experiment artifacts.

Repeat the check from the experiment code directory with `python -B rebuild_replacements.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-development-inventory.json ../../docs/experiments/ml-data-quality/ireland-product-provenance.json ../../docs/experiments/ml-data-quality/maritime-replacement-check.json`.

## ML-RUN-2026-12-12-09 — Alternate maritime pass

Selected the Gulf of Oman pass `038490` for development validation. Its 82 positive and 35 negative water-only labels fit the crop-size limit. The verified catalogue footprint fully contained all 82 positives and 25 negatives. Four of those negatives had mask dimensions that disagreed with the XML grid and were excluded before imagery acquisition. Ranked positives by annotation fraction and chose nearby eligible negatives as controls. [Alternate pass evidence](maritime-alternate-pass.json)

All eight rebuilt crops had full provider coverage and retained paired 2 × 2 tiles. Three positives (`857`, `896`, `898`) showed interference in the marked region after masking. The fourth positive (`893`) had ambiguous overlap and was excluded from the pilot. The four negative controls had empty masks and no comparable stripe in visual review. The paired tiles retained in positive 857 included 144,563 touching the annotation, and its marked VH median was 3.95 dB above nearby unmarked pixels when masked.

The 55,418,368 accepted response bytes brought allocated storage to 2.99 GB. The largest initial reservation plus measured allocation was below 3.30 GB against the 5 GB budget. The three test passes stayed held out, and no test labels or imagery were opened.

Froze four fitting patches from two passes in the North Sea and Baltic, and seven development validation patches from the new Gulf of Oman pass. The pilot uses a linear ridge head on frozen encoder embeddings, a linear backscatter-only baseline and a training-majority reference. It chooses the threshold using a fixed validation grid and records the model and input hashes. The selection uses independently reviewed development patches from one validation pass. A separate frozen protocol and sufficient sealed test coverage are required for an integration decision. [Frozen split and pilot settings](maritime-development-split.json)

Rebuild this pass from the experiment code directory with `python -B rebuild_alternate_pass.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-development-inventory.json ../../docs/experiments/ml-data-quality/maritime-alternate-pass.json`.

## ML-RUN-2026-12-12-10 — Development pilot fit

Fit the binary linear head on four calibrated development patches from two passes. The model consumed pooled frozen OlmoEarth Nano embeddings from complete 2 × 2 paired tiles. The backscatter baseline used VV and VH mean and standard deviation in dB over the same surviving tiles. Only the fitting split contributed feature scaling and fitted coefficients. Threshold selection used the seven reviewed Gulf of Oman patches in the frozen development protocol. [Protocol and input hashes](maritime-development-split.json)

| Method | Correct / total | False positives | Missed positives | Development F1 |
| --- | ---: | ---: | ---: | ---: |
| Frozen encoder with a fitted linear head | 7 / 7 | 0 | 0 | 1.00 |
| Simple backscatter baseline | 7 / 7 | 0 | 0 | 1.00 |
| Training-majority reference, tie defaults to negative | 4 / 7 | 0 | 3 | 0.00 |

Both fitted approaches tied on these selected examples. The seven patches are from one acquisition and their labels were used to select the thresholds. The encoder head's scores saturated at the clipping endpoints. Positive crops retained 55.8–85.4% of footprint pixels after paired masking. Controls retained 13.3–18.9%. Differences in retained pixels or backscatter could contribute to the separation. The results demonstrate that fitting and scoring work end to end on calibrated development data. They do not establish an accuracy estimate or an advantage over the simpler method on new data. [Scores, diagnostics and artifact fingerprints](maritime-development-pilot.json)

All 11 embeddings repeated with zero maximum absolute difference. The encoder state hash was identical before and after fitting. The fitted head is stored locally in the experiment artifact directory, with its hash recorded in the evidence. Wall time was 92.6 seconds with peak process RSS of about 535 MiB. Allocated storage remained at 2.99 GB against the 5 GB budget. All 25 offline experiment tests passed. No test labels or imagery were opened.

**ML-3 development pilot complete.** The three original test passes remain sealed. Held-out scoring awaits a frozen evaluation protocol and sufficient test coverage. The ML-6 decision remains to continue separately, and application integration remains deferred.

Reproduce the local pilot with `python -B train_development_head.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-development-inventory.json ../../docs/experiments/ml-data-quality/maritime-development-split.json ../../docs/experiments/ml-data-quality/run.json` from the experiment code directory.

## ML-RUN-2026-12-12-11 — Held-out eligibility

Committed and pushed the evaluation protocol as `91bbc1d` before opening the held-out label archive for this check. It pins the fitted head and baseline, encoder revision, data hashes, identical preprocessing, threshold 0.50 for the encoder head and threshold 0.75 for the backscatter baseline. The minimum support is two independent passes with at least two qualified patches in each class per pass. Multiple patches from the same pass share acquisition conditions. The frozen protocol specifies candidate order and limits, comparison metrics and stop conditions. [Frozen evaluation protocol](maritime-heldout-protocol.json)

| Held-out pass | Published positive / negative labels | Water-only positive / negative labels |
| --- | ---: | ---: |
| `S1A 031860` | 9 / 13 | 0 / 0 |
| `S1A 032570` | 13 / 12 | 0 / 0 |
| `S1A 039587` | 23 / 24 | 23 / 24 |

The existing Natural Earth coastline screen classified 47 of 94 annotated footprints as fully over water. All 47 came from `S1A 039587`. They passed the local crop-size, label-mask and exact SLC-to-GRD mapping checks. Catalogue and provider coverage checks were unnecessary because the metadata screen already left fewer than two distinct eligible passes. [Eligibility evidence and protocol hash](maritime-heldout-eligibility.json)

**Held-out comparison inconclusive for insufficient independent support.** No held-out imagery was requested and no comparative scores were produced. The labels were used for eligibility only. No test passes entered training or tuning, and the fitted artifacts, thresholds and protocol stayed fixed. The development result still ties the simple baseline. ML-6 remains at continue separately and optional application integration remains deferred.

Allocated experiment storage was 2.99 GB before and after the screen, within the 5 GB budget. The screen took 11.1 seconds and all 26 offline tests passed. Reproduce the eligibility result from the experiment code directory with `python -B screen_heldout.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-heldout-protocol.json`. The command produces local patch-level records. The versioned evidence reports aggregate class counts.

## ML-RUN-2026-12-12-12 — Frozen comparison on two maritime passes

Reserved the 28 March 2020 Baltic acquisition `S1A 031878` before acquiring or reviewing its imagery. The pass comes from OpenSAR's published training partition. Its labels and catalogue metadata had been inventoried, and its imagery had never been used for DarkVessels fitting, validation, tuning or visual development checks. The addendum added this pass to the project evaluation while retaining the original protocol hash, three original test passes, models, thresholds, input rules, selection order and support criteria. Commit `898b6d5` was pushed before acquisition. [OpenSAR partition description](https://opensarinsightweb.web.uah.es/rfi_detection.html#) · [Frozen addendum](maritime-heldout-addendum.json) · [Original protocol](maritime-heldout-protocol.json)

Both passes had online exact GRD originals and corresponding cloud-optimised products with identical catalogue footprints and acquisition timestamps. Reapplied the same coastline, label-mask, crop-size and catalogue coverage checks, and attempted the first six qualifying patch IDs per class and pass. All 23 bounded calibrated requests passed source, grid, full provider coverage and paired-tile checks. The two other original test passes had zero water-only patches. [Copernicus query by name](https://documentation.dataspace.copernicus.eu/APIs/OData.html#query-by-name)

| Held-out pass | Water-only labels with / without RFI | Full catalogue coverage with / without RFI | Calibrated crops with / without RFI |
| --- | ---: | ---: | ---: |
| `S1A 031878` · Baltic | 5 / 9 | 5 / 9 | 5 / 6 |
| `S1A 039587` · Original test partition | 23 / 24 | 11 / 24 | 6 / 6 |

The 23 accepted responses totalled 174,381,568 bytes. Allocated storage grew from 2.97 GB to 3.14 GB. The largest preflight reservation plus measured allocation was 3.81 GB against the 5 GB limit. Raw test imagery and patch-level input records are local experiment artifacts.

| Frozen method | Positive detections / 11 | False alarms / 12 | Precision | Recall | F1 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Encoder head at 0.50 | 0 / 11 | 0 / 12 | Undefined | 0.000 | 0.000 |
| Backscatter baseline at 0.75 | 2 / 11 | 0 / 12 | 1.000 | 0.182 | 0.308 |
| Majority reference | 0 / 11 | 0 / 12 | Undefined | 0.000 | 0.000 |

The encoder head flagged no patches. Both baseline detections were on the Baltic pass, where it detected 2 of 5 positives. Both fitted models missed all six positives on the original test pass. Pooled paired-pixel retention ranged from 24.9–55.0% in positive crops and 20.7–34.7% in negative crops. Retention varied by pass and class. The comparison covers only two acquisitions and a capped, label-screened sample, which limits generalisation. [Per-pass scores and error IDs](maritime-heldout-comparison.json)

All 23 embeddings repeated with zero maximum absolute difference. The encoder and fitted-artifact hashes matched the frozen versions before and after the comparison. The two methods used the same crops, and the evaluation passes stayed out of fitting and tuning. Frozen score execution took 197.8 seconds and peak process RSS was about 436 MiB. Allocated storage remained at 3.14 GB. All 27 offline tests passed.

**ML-3 held-out comparison complete. ML-6 decision is to continue separately.** The encoder missed all labelled interference in this sample, and the simple baseline detected fewer than one in five positives. Optional application integration remains deferred. [Updated checkpoints](evidence-index.md#progress-checkpoints)

From the experiment code directory, reproduce input eligibility and the cached crop check with `python -B acquire_heldout.py <isolated-artifact-directory> ../../docs/experiments/ml-data-quality/maritime-heldout-protocol.json ../../docs/experiments/ml-data-quality/maritime-heldout-addendum.json ../../docs/experiments/ml-data-quality/maritime-development-split.json ../../docs/experiments/ml-data-quality/maritime-heldout-comparison.json`. Save stdout as a local acquisition manifest. Run `python -B score_heldout.py <isolated-artifact-directory> <protocol-json> <addendum-json> <development-split-json> <local-acquisition-manifest>` for fixed scoring. The commands reuse verified cached imagery when available.
