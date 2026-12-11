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
