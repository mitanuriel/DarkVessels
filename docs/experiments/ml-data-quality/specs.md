# DarkVessels — ML Data Quality Experiment

**Version:** 0.3 | ML-1 | Draft for review  
**Companion:** [constitution.md](constitution.md)

## 1. Purpose and scope

Determine whether a lightweight ML classifier can flag potential radio frequency interference (RFI) in Sentinel-1 imagery and whether its value justifies its infrastructure cost. Assess software QA, data QA and ML QA independently.

**In scope:** isolated local inference, classifier training, baseline comparison, Copernicus compatibility, resource measurements and an evidence-based recommendation.

**Out of scope:** permanent application integration, changes to core services/CI/CD, deployment, vessel detection, AIS, image restoration, automatic rejection, Sentinel-2 and full foundation-model training/fine-tuning.

**Starting candidates:** OlmoEarth v1.2 Nano (frozen encoder + classification head); bounded OpenSAR Insight GRD VV/VH subset; numerical Copernicus raster; local M1/16 GB; provisional 5 GB peak additional storage. Compare against a majority-class reference and a simple statistical baseline if data permit. ClearSAR is a fallback requiring review. Compatibility and licensing remain to be verified.

## 2. User stories and acceptance criteria

The sole project owner acts as developer, QA engineer and project evaluator. These are responsibilities, not separate stakeholders.

### ML-US-01 — Run a local experiment

As a developer, I want an isolated and repeatable ML experiment so that I can establish technical feasibility without changing DarkVessels.

**Acceptance criteria:** approved bounded setup, valid samples, working encoder, trained classifier and a controlled Copernicus compatibility check. (ML-AC-01, ML-AC-02, ML-AC-03, ML-AC-04, ML-AC-05, ML-AC-06, ML-AC-07, ML-AC-10, ML-AC-11, ML-AC-12)

### ML-US-02 — Verify ML quality

As a QA engineer, I want to verify software behaviour, data quality and model predictions independently so that I can assess the reliability of the ML system.

**Acceptance criteria:** invalid inputs rejected; consistent preprocessing; independent scene splits; correct metrics; held-out evaluation against a baseline; explicit unavailable outcomes. (ML-AC-02, ML-AC-03, ML-AC-04, ML-AC-06, ML-AC-07, ML-AC-08, ML-AC-09)

### ML-US-03 — Assess incoming satellite data

As a QA engineer, I want an automated quality assessment of acquired Sentinel-1 imagery so that potentially RFI-affected data can be flagged for further review.

**Acceptance criteria:** the local result distinguishes potential RFI, no RFI flagged and unavailable assessment; no false quality guarantee or automatic rejection. Real Copernicus compatibility is checked separately. (ML-AC-09, ML-AC-10)

### ML-US-04 — Decide on integration

As a project evaluator, I want documented model performance, resource measurements and limitations so that I can make an evidence-based integration decision.

**Acceptance criteria:** reproducible results, baseline comparison, documented resource use and an explicit recommendation; core remains unchanged. (ML-AC-08, ML-AC-11, ML-AC-12, ML-AC-13, ML-AC-14)

## 3. Functional requirements

| ID | The experiment shall… | Story |
| --- | --- | --- |
| ML-FR-01 | Establish an isolated local environment with approved artifact licences, versions and resource bounds before acquisition. | ML-US-01 |
| ML-FR-02 | Obtain a bounded labelled Sentinel-1 GRD subset with original scene IDs and verified binary RFI label semantics. | ML-US-01, ML-US-02 |
| ML-FR-03 | Validate and preprocess numerical radar data against the model's band, unit, dimension and mask contract; reject unsupported inputs. | ML-US-01, ML-US-02 |
| ML-FR-04 | Load the pretrained encoder and produce finite, correctly shaped embeddings; record resource use. | ML-US-01 |
| ML-FR-05 | Train and version a binary classification head with the encoder frozen; use validation data for selection and tuning. | ML-US-01, ML-US-02 |
| ML-FR-06 | Evaluate the classifier and simpler baseline on the same independent labelled test scenes; report metrics and limitations. | ML-US-02, ML-US-04 |
| ML-FR-07 | Return a qualified RFI assessment, including unavailable/unsupported outcomes. | ML-US-02, ML-US-03 |
| ML-FR-08 | With explicit approval, obtain a bounded numerical Copernicus raster and verify model input/inference compatibility separately from accuracy. | ML-US-01, ML-US-03 |
| ML-FR-09 | Record reproducible evidence, resource measurements and a justified integration, further investigation or rejection recommendation. | ML-US-04 |

## 4. Quality requirements

| ID | Requirement |
| --- | --- |
| ML-QR-01 | TDD and traceability; deterministic, offline default tests without real credentials, datasets or checkpoints. |
| ML-QR-02 | Verify data integrity, provenance, annotations and consistent preprocessing; missing/uncertain labels are not negative labels. |
| ML-QR-03 | Disjoint scene/group-level train, validation and test splits before fitting; record class distribution and exclude debugging samples from final tests. |
| ML-QR-04 | Freeze metrics, threshold, baseline and minimum independent test support before final evaluation; no test-set tuning. Report imbalance and undefined metrics. |
| ML-QR-05 | Record code, data/model revisions, splits, dependencies, preprocessing, seeds, settings, artifact IDs and reproducibility tolerances. |
| ML-QR-06 | Respect the provisional 5 GB peak storage ceiling and agreed RAM, free-space and time limits; stop safely if exceeded. |
| ML-QR-07 | Measure training time, inference latency, CPU, peak RAM and disk use; distinguish acquisition, preprocessing and inference where measured. |
| ML-QR-08 | Preserve core workflows, data, configuration and CI/CD. No merge to `develop` or `main`. |
| ML-QR-09 | Verify permitted artifact use; protect secrets, bound file/network operations and handle failures explicitly. |
| ML-QR-10 | Separate software, data and ML quality claims; report representativeness, uncertainty and unavailable observations. |

## 5. Acceptance scenarios (Given–When–Then)

**Layers:** S = software test; D = data QA; M = ML evaluation; E = evidence review. Each scenario is specified before implementation.

| ID / layer | Given | When | Then | Trace |
| --- | --- | --- | --- | --- |
| ML-AC-01 / E | Candidate artifacts and local hardware | Preflight runs | Record licences, versions, free space and peak resource estimate; block unresolved access or limits. | ML-FR-01; ML-QR-06, ML-QR-09 |
| ML-AC-02 / S,D | A labelled sample | Input/label validation runs | Accept valid samples with known scene and label; reject ambiguous or missing annotations. | ML-FR-02, ML-FR-03; ML-QR-01, ML-QR-02 |
| ML-AC-03 / S | Missing bands, invalid shape/units, invalid numerical values, no valid pixels or unsupported format | Validation runs | Return safe rejection/unavailable; do not invoke encoder. Respect valid-data masks. | ML-FR-03, ML-FR-07; ML-QR-01, ML-QR-02, ML-QR-09 |
| ML-AC-04 / S,D | Numerical fixture with independent expected output | Preprocessing runs | Bands, units, shape and masks match the agreed contract/tolerance for training and inference. | ML-FR-03; ML-QR-01, ML-QR-02, ML-QR-05 |
| ML-AC-05 / M,E | Approved checkpoint and compatible sample | Local inference runs | Produce finite embedding of expected shape; record time and resource use. Otherwise document blocker. | ML-FR-04; ML-QR-05, ML-QR-06, ML-QR-07 |
| ML-AC-06 / S,D | Train/validation/test manifest | Split is checked before fitting | No scene/group overlap; class support recorded. Missing provenance or leakage blocks independent evaluation. | ML-FR-05, ML-FR-06; ML-QR-02, ML-QR-03, ML-QR-04 |
| ML-AC-07 / M | Labelled training split and frozen encoder | Classifier trains | Save versioned head and settings; verify encoder weights unchanged; use designated splits only. | ML-FR-05; ML-QR-03, ML-QR-05, ML-QR-06 |
| ML-AC-08 / S,M | Known prediction fixture; separately, frozen evaluation protocol and untouched test scenes | Metrics/evaluation run | Fixture metrics match reference; classifier and baseline report precision, recall, F1, confusion matrix, support, false positives/negatives and limitations. | ML-FR-06; ML-QR-01, ML-QR-04, ML-QR-10 |
| ML-AC-09 / S | Stub scores, fixed decision rule and invalid/unavailable inputs | Assessment runs | Return correct qualified status; errors never become `no_rfi_flagged`. | ML-FR-07; ML-QR-01, ML-QR-09, ML-QR-10 |
| ML-AC-10 / D,M,E | Approved bounded Copernicus request and frozen input contract | Numerical raster is acquired and assessed | Record provenance, validation, outcome/blocker and timings; no accuracy claim without independent labels. | ML-FR-08; ML-QR-02, ML-QR-06, ML-QR-07, ML-QR-09, ML-QR-10 |
| ML-AC-11 / S,E | Operation outside agreed resource limits | Preflight or resource control runs | Refuse or stop safely; record deviations; do not delete unrelated files. | ML-FR-01, ML-FR-09; ML-QR-06, ML-QR-09 |
| ML-AC-12 / M,E | Completed run and versioned manifest | Run is reviewed/repeated | Recover inputs, settings, splits and measurements; compare repeats within declared tolerances. | ML-FR-09; ML-QR-05, ML-QR-07, ML-QR-10 |
| ML-AC-13 / S,E | Core baseline and experimental branch | Diff and regression checks run | Core behaviour, configuration and offline test policy remain unchanged; no merge. | ML-FR-09; ML-QR-01, ML-QR-08, ML-QR-09 |
| ML-AC-14 / E | Recorded stage evidence | Final review runs | Report pass/fail/blocked/not run and justified recommendation; distinguish observations from hypotheses. | ML-FR-09; ML-QR-05, ML-QR-07, ML-QR-10 |

## 6. Assessment contract

| Status | Meaning |
| --- | --- |
| `potential_rfi` | Possible interference; review recommended. |
| `no_rfi_flagged` | No interference flagged under the decision rule; not a quality guarantee. |
| `assessment_unavailable` | Unsupported input, invalid data or failed/unreliable inference. |

Include model/version and safe reason when applicable. No result modifies an order or removes data. Local output only.

## 7. Decision gates and open clarifications

- **ML-1:** Review constitution/specs, then plan and tasks before implementation.
- **ML-2:** Verify licence, input contract, bounded sample access and local inference within approved limits.
- **ML-3:** Verify scene IDs, class support and label semantics; freeze threshold, baseline and minimum performance/support using development data before final test; train and evaluate. Insufficient evidence = inconclusive.
- **ML-4:** Verify bounded Copernicus compatibility; record limitations.
- **ML-6:** Review reproducibility, predictive quality, resources and potential value; recommend integrate, continue separately or reject.
- **ML-5:** Deferred integration only after evidence, licence resolution, owner and supervisor approval, scope revision and separate test-first plan. Preserve the core when ML is unavailable. Actual deployment overhead remains unmeasured.

The technical plan must resolve exact revisions/dependencies, preprocessing, subset/extraction budget, free-space reserve, memory/time limits, repository status and approved live request bounds. No arbitrary accuracy target or capability pass is assumed.

**Source basis:** approved `DarkVessels_ML_Forundersoegelse_v0.1.docx`, consolidated handover, revised problem formulation and core SDD artifacts. See feasibility study for external references.
