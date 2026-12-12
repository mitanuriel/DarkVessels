# DarkVessels — Optical Data Quality Experiment

**Version:** 0.1 | OPT-1 | Owner approved  
**Date:** 12 December 2026  
**Status:** OPT-1 closed. The owner approved the isolated optical scope, class mappings and independent evaluation criteria. Authorization covers offline OPT-T01–OPT-T09. Live acquisition, operational limits, fitting, held-out evaluation and application expansion remain subject to their approval gates.  
**Structural reference:** RFI experimental `specs.md` v0.3. Engineering principles inherited from its `constitution.md` v0.2; the owner approved the optical scope separately at OPT-1.

## 1. Purpose and scope

> Under which circumstances does ML-based satellite data quality assessment provide sufficient added value over conventional quality assurance to justify increased infrastructure complexity?

The experiment supports Elina Kamby's UCL hovedopgave on reconstructing and quality-assuring a stable, reproducible, testable container-based DevOps environment. It evaluates whether optical cloud and cloud-shadow segmentation improves satellite-data QA enough to justify additional dependencies and resource use. It separates software QA, data QA and ML QA.

**Prior evidence:** The Sentinel-1 RFI experiment used OpenSAR labels, calibrated GRD VV/VH rasters, a frozen OlmoEarth v1.2 Nano encoder with a fitted head, and a backscatter baseline. Acquisition, preprocessing, provenance and repeatable embeddings were demonstrated. Both methods scored 7/7 on a development validation pass used for threshold selection, after fitting on four patches. On 23 held-out water-only crops from two independent passes, the encoder detected 0/11 positives (F1 = 0.000), the baseline 2/11 (F1 = 0.308); both flagged 0/12 negatives. Small fitting and evaluation cohorts and differences in usable-pixel retention limit interpretation. This is a transfer failure of the evaluated setup, not proof that ML is unsuitable; its cause remains unresolved. ML-3 and ML-6 are complete; ML-5 remains deferred. Preserve all original evidence and reserved RFI evaluation passes outside future tuning.

**In scope:** one bounded optical input/label-alignment check; CloudSEN12+ development; a frozen Nano encoder with lightweight spatial segmentation head; independent MARIDA maritime evaluation if eligible; SCL and CLD comparison; local repeatability, resource measurements and recommendation.

**Out of scope:** changes to the approved core application, core CI/CD, deployment, cloud provisioning, automatic rejection, vessel detection, AIS, image restoration, full-model training/fine-tuning and a second RFI experiment. The validated live application path is a bounded Sentinel-1 preview, not Sentinel-2 fulfilment. The earlier constitution explicitly excluded Sentinel-2; this specification is a distinct proposed scope, not a revision of the completed RFI experiment.

**Intended use (conditional):** a future optional indicator could show where cloud or shadow may obscure imagery so an analyst can inspect the flagged regions, assess suitability or request another acquisition. No actual analyst stakeholder or user study is assumed; reduced manual review and downstream processing are hypotheses, not measured benefits.

## 2. User stories and acceptance criteria

The sole project owner acts as developer, QA engineer and project evaluator. These are responsibilities, not separate stakeholders.

| ID | User story | Acceptance scenarios |
| --- | --- | --- |
| OPT-US-01 | As a developer, I want an isolated, bounded and repeatable optical experiment so that I can establish compatibility without changing DarkVessels. | OPT-AC-01–05, 07, 10–12 |
| OPT-US-02 | As a QA engineer, I want independent software, data and ML checks so that I can assess reliability rather than merely demonstrate inference. | OPT-AC-02–08, 12 |
| OPT-US-03 | As a QA engineer, I want qualified cloud/shadow results so that potentially obscured imagery can be identified for review without implying that unflagged data are reliable. | OPT-AC-03, 08–10 |
| OPT-US-04 | As a project evaluator, I want a fair baseline comparison and measured overhead so that I can justify retaining or rejecting an ML extension. | OPT-AC-06, 08, 11–14 |

## 3. Functional requirements

| ID | The experiment shall… | Story |
| --- | --- | --- |
| OPT-FR-01 | Establish an approved isolated environment, verify permitted artifact use, pin revisions and enforce resource guards before acquisition. | OPT-US-01 |
| OPT-FR-02 | Select bounded densely annotated CloudSEN12+ L2A development data and a candidate independent MARIDA test cohort with traceable acquisition and label provenance. | OPT-US-01, 02 |
| OPT-FR-03 | Validate and preprocess optical inputs and labels under a versioned spatial, band, reflectance, normalization, padding and mask contract. | OPT-US-01, 02 |
| OPT-FR-04 | Load the pinned encoder and produce finite spatial features and aligned segmentation output; preserve pixel/token location rather than relying on a global pooled embedding. | OPT-US-01 |
| OPT-FR-05 | Fit and version a lightweight four-class segmentation head on designated training data with encoder weights unchanged; tune only on development validation data. | OPT-US-01, 02 |
| OPT-FR-06 | Compare frozen ML predictions against SCL (cloud and shadow) and CLD (cloud only) on the same independent acquisitions, grid and eligible labelled pixels. | OPT-US-02, 04 |
| OPT-FR-07 | Produce a qualified local assessment with aligned masks, provenance, coverage and explicit unavailable/unsupported outcomes. | OPT-US-02, 03 |
| OPT-FR-08 | With explicit approval, match bounded Copernicus L2A input to source labels and baseline layers; verify alignment and compatibility separately from predictive quality. | OPT-US-01, 03 |
| OPT-FR-09 | Record reproducible evidence, paired quality/cost comparisons, limitations and a justified recommendation; preserve the core application. | OPT-US-04 |

### 3.1 Inputs, labels and comparison contract

| Input | Requirement / dependency |
| --- | --- |
| CloudSEN12+ | Candidate release 1.1.2 as listed on the dataset card; pin the actual release/revision and sample IDs. Use `cloudsen12-l2a` with `high` annotations, not scribble, unlabelled or model-generated targets. The published collection is too large for the budget; verify bounded sample access without bulk acquisition. Classes: 0 clear, 1 thick cloud, 2 thin cloud, 3 shadow; 99/no-label and padding excluded. Ai2 provides a four-class Sentinel-2 L2A segmentation configuration; verify the existing Nano checkpoint's exact input contract. |
| MARIDA | Candidate independent test set, not training data. Handover inventory: 45 cloud-labelled patches in 9 date/tile groups and 13 shadow-labelled patches in 8 groups; two product matches at catalogue level. Counts and matches are preliminary, not eligible support. Distributed ACOLITE reflectance omits B09 (required by the pinned encoder per handover). Prefer original acquisition-matched Copernicus L2A rasters; do not silently substitute bands or equate ACOLITE and L2A. |
| Copernicus | Use bounded numerical L2A reflectance, required optical bands (including B09), SCL, CLD and `dataMask`. Record product IDs, sensing time, spacecraft, grid/CRS, processing baseline, units, resampling, valid footprint and harmonization. No mixed-acquisition mosaics. |

**Alignment gate:** one small approved development/non-scoring check shall verify band order, scaling, normalization, shape, masks, padding, product identity, georeferencing and pixel-label alignment. Pin a common evaluation grid (proposed: 10 m reference grid with categorical nearest-neighbour mapping and documented CLD resampling); account for native coarser resolution and do not claim new spatial detail. Verify the registration against independent source geometry and fixed visual/numerical checks. Any acquisition inspected for debugging is excluded from final evaluation. If alignment, access, licensing or resource bounds fail, stop rather than invent missing data or silently change the target.

**Primary class mapping (proposal):** merge CloudSEN12+ thick/thin cloud into `cloud` for scoring; keep shadow separate. MARIDA: explicit cloud and cloud-shadow labels map to the respective classes; clear-water negatives require independently confirmed cloud/shadow-free labelled water, not merely a water category or absence of annotations. Ignore other/ambiguous/unlabelled pixels. SCL: 8/9/10 → cloud, 3 → shadow; 7 is unclassified/low probability and does not trigger a cloud flag in the primary mapping; 0/1 are unavailable/invalid, not clear. Other valid SCL classes produce no target flag. CLD: cloud flag at a threshold selected on development validation data, using its 0–100 percent scale; no shadow prediction. Freeze mappings and threshold-selection rules before fitting; freeze actual thresholds and model artifacts before held-out scoring. Provider outputs are comparators, not ground truth or model inputs.

## 4. Quality requirements

| ID | Requirement |
| --- | --- |
| OPT-QR-01 | **Software QA:** TDD (Red–Green–Refactor), offline deterministic fixtures and replaceable boundaries. Default tests require no credentials, real checkpoints, large datasets or network calls. |
| OPT-QR-02 | **Data QA:** integrity, original acquisition identity, spatial registration, correct bands/units, masks and annotation semantics. Distinguish invalid inputs, ambiguous labels and true negatives; no silent padding-as-clear. |
| OPT-QR-03 | Split by acquisition/pass before fitting; group overlapping tiles/patches and related ROIs to prevent leakage across training, development validation and MARIDA test data. Record exclusions and class/group support. |
| OPT-QR-04 | **ML QA:** version comparison protocol, eligibility rules, metrics, support floors, decision criteria and tuning rules before fitting; freeze fitted artifacts and thresholds before scoring. No tuning on held-out imagery or scores. |
| OPT-QR-05 | Record code, dataset/checkpoint revisions, licenses, samples, splits, hashes where feasible, settings, seeds, dependencies, preprocessing, masks and repeatability tolerances. Version the head separately; verify encoder hash unchanged. |
| OPT-QR-06 | Local M1/16 GB, CPU and small batches. Hard 5 GB peak additional storage including dependencies, archives, caches, extraction, temporary files and outputs. No full dataset download. Recheck available headroom and recover previous plan's free-space, RAM, time, stream/download and live-request guards before selecting assets. Apply inherited limits unless an explicit approved change is stricter or justified; do not relax the 5 GB ceiling. |
| OPT-QR-07 | Measure training time separately; compare end-to-end local assessment latency, CPU time/utilization, peak memory and storage on paired workloads, documenting incremental cost and operational complexity. |
| OPT-QR-08 | Isolated branch only after approval. No changes to core source, data, configuration, CI/CD or deployment and no merge to `develop`/`main`. |
| OPT-QR-09 | Verify dataset/model/software/derivative-use terms for this academic maritime QA purpose; unresolved permission blocks use. Keep secrets, restricted artifacts, data and environments out of Git; live requests are bounded and explicitly approved. |
| OPT-QR-10 | Report observations, uncertainty, exclusions and limitations separately from hypotheses; no area-wide, product-readiness or production-performance claims unsupported by evidence. |

### 4.1 Evaluation and measurable decision criteria (proposed for approval)

**Common evaluation population:** valid, explicitly labelled pixels on the predeclared common grid, chosen independently of predictions. Report usable-pixel retention and exclusions by acquisition and class; never improve a score by dropping difficult ML outputs. A failed/missing method result is recorded as unavailable, not clear; include missed positives in an availability-aware recall calculation and do not pass the comparison if a method cannot cover the required eligible cohort.

| Measure | Definition / proposed criterion |
| --- | --- |
| Minimum independent support | At least 5 disjoint eligible acquisition groups per target class (cloud, shadow) and 5 for verified clear water; at least 50 eligible reference pixels of the relevant class per counted group. Groups may overlap across classes, not across splits. Group counts, not pixel counts alone, govern evidence sufficiency. |
| Recall | TP / (TP + FN), separately for cloud and shadow; primary result is the mean of per-acquisition recalls over groups with positive class support. Also report pooled pixel recall, precision, F1, IoU, confusion counts, class support and undefined metrics. |
| False flags | Among verified clear-water pixels, fraction flagged as cloud **or** shadow. Report per-class, combined, pooled and acquisition-macro rates. Proposed gate: combined macro rate ≤ 5% and no more than 2 percentage points above SCL's combined rate. |
| Meaningful gain | Proposed: ≥ 10 percentage points improvement in acquisition-macro recall for at least one target relative to its relevant provider comparator; other target must lose no more than 5 points. For cloud use the larger macro recall of the two frozen cloud comparators (SCL and CLD; ties use SCL); for shadow use SCL. Require the false-flag gate and improvement in a majority of supported groups against that same comparator for the improved class. |
| Uncertainty | Paired per-acquisition differences, range and support; report appropriate grouped uncertainty estimates where sample size permits. Pixels within a scene are correlated. Five groups are a pilot evidence floor, not proof of population-level reliability. |
| Incremental overhead | Same hardware, grid, workload and repeated cold/warm runs; report median and p95 latency (sample count), CPU-seconds/utilization, peak process-tree memory, peak additional disk, artifact/dependency sizes and extra acquisition/preprocessing costs. Separate common costs from ML-only costs; disclose failures and retries. |
| Operational acceptability | 5 GB cap and inherited run guards are mandatory. Freeze owner-approved numerical latency, memory and CPU budget for the representative workload before fitting (exact prior guard values and product latency budget are pending review). Document additional dependencies, artifact/version management, failure modes, monitoring and rollback needs. No claim of acceptable operational cost until limits and evidence are reviewed. |

**Outcome rules:** `improvement` = eligible completed comparison meets quality gain and false-flag criteria; `no_meaningful_gain` = sufficient evidence but criteria are not met; `insufficient_evidence` = inadequate independent support, unresolved alignment/rights, incomplete required coverage or protocol violation. Record any safety/resource stop separately as blocked. A quality improvement with unacceptable or unknown overhead does not justify integration. None of these research outcomes alone authorizes application changes.

## 5. Acceptance scenarios (Given–When–Then)

**Layers:** S = software test; D = data QA; M = ML evaluation; E = evidence review. Define deterministic failing tests first. An executed evaluation can pass its procedure even when the model fails the quality gate.

| ID / layer | Given | When | Then | Trace |
| --- | --- | --- | --- | --- |
| OPT-AC-01 / E | Proposed optical scope and candidate artifacts | Preflight is reviewed | Record approval, pinned versions, permissions, free space and inherited resource bounds; block unresolved items. | FR-01; QR-06,09 |
| OPT-AC-02 / S,D | A labelled sample and acquisition metadata | Eligibility validation runs | Confirm origin, label mapping, validity and grid; exclude ambiguous/unlabelled pixels and reject missing provenance. | FR-02,03; QR-01,02 |
| OPT-AC-03 / S | Invalid bands/units, shape, mask, non-finite data or zero valid pixels | Input validation runs | Safely reject/return unavailable; do not invoke encoder or label as clear. | FR-03,07; QR-01,02,09 |
| OPT-AC-04 / S,D | Numerical/spatial fixtures with known answers | Preprocessing runs | Correct band ordering, scaling, padding, grid alignment and valid/label masks within declared tolerance; no label interpolation artefacts. | FR-03; QR-01,02,05 |
| OPT-AC-05 / M,E | Approved checkpoint and aligned development input | Inference runs | Finite spatial features and shape-correct segmentation output; repeatability and measured resource use recorded, or blocker documented. | FR-04; QR-05–07 |
| OPT-AC-06 / S,D,E | Versioned acquisition/split manifest and comparison protocol | Pre-fit review runs | Confirm no group overlap or debugging data in test cohort; freeze eligibility, support floors, metrics and selection rules. Leakage blocks scoring. | FR-02,05,06; QR-03,04 |
| OPT-AC-07 / M,E | Approved training and separate validation data | Head is fitted and selected | Save versioned head, seeds/settings, model and baseline thresholds; encoder hash unchanged; test data untouched. | FR-05; QR-03–06 |
| OPT-AC-08 / S,M | Known metric/mapping fixtures; separately, frozen methods and held-out labels | Comparison runs | Fixture metrics match reference; all methods use the same cohort/grid; report per-group and pooled quality, support, retention, availability and decision criteria. | FR-06; QR-01,04,10 |
| OPT-AC-09 / S | Stub masks, valid pixels and failed/missing outputs | Assessment is formed | Return qualified aligned masks/status and safe reasons; never interpret unavailable as no flag or automatically reject data. | FR-07; QR-01,09,10 |
| OPT-AC-10 / D,M,E | Approved bounded L2A request and non-scoring reference | Input/label alignment check runs | Record matched acquisition, B09/units/grid, label registration, SCL/CLD and dataMask compatibility; exclude debugging acquisition; block unsupported input. No accuracy claim. | FR-03,08; QR-02,06,09,10 |
| OPT-AC-11 / S,E | Simulated excess resource use; separately, paired workloads | Guards and measurements run | Refuse/stop safely without deleting unrelated files; report incremental CPU, memory, latency, disk and cost evidence. | FR-01,09; QR-06,07,09 |
| OPT-AC-12 / M,E | Versioned run manifest and repeatable sample | Run is reviewed/repeated | Recover all relevant inputs/settings; compare masks/results within approved tolerances and report differences. | FR-04,09; QR-05,07,10 |
| OPT-AC-13 / S,E | Pinned core baseline and experimental branch | Scope diff and applicable regressions are checked | Core and default test policy remain unchanged; report executed, failed and skipped checks; no merge. | FR-09; QR-01,08,09 |
| OPT-AC-14 / E | Recorded stage evidence and frozen criteria | Final review runs | Document pass/fail/blocked/not run, quality outcome, cost assessment, limitations and justified recommendation. | FR-09; QR-04,05,07,10 |

*Trace shorthand:* `FR-xx` and `QR-xx` refer to `OPT-FR-xx` and `OPT-QR-xx` respectively. The later plan/tasks shall link these IDs to tests and evidence.

## 6. Assessment contract and QA boundary

| Status | Meaning |
| --- | --- |
| `potential_obscuration` | Cloud and/or shadow flagged on valid pixels; review recommended. |
| `no_obscuration_flagged` | No target flag under the frozen rule on assessed pixels; not proof of clear or otherwise suitable imagery. |
| `assessment_unavailable` | Unsupported, invalid, missing, failed or unreliable input/output; safe reason provided. |

Local output includes acquisition ID, grid and extent, valid/assessed mask, class masks, model and preprocessing versions, method/threshold, coverage and reasons for unavailable portions. Mixed coverage is explicit. Do not equate `dataMask` with cloud-free area: it measures valid-data coverage of the requested footprint. Whole-area obscuration accuracy requires a dense independent reference; sparse MARIDA labels support only labelled-pixel claims. No order modification or automatic data removal.

**Architectural intent:** conventional QA belongs in acquisition/review (coverage via `dataMask`, metadata validation, provider-reported RFI where available); ML is an optional additional assessment. Missing provider RFI reports mean unknown, and a report may miss residual interference. These are candidate capabilities, not delivered features. A future ML outage must not block acquisition or turn an unavailable result into a pass.

## 7. Decision gates and open clarifications

| Gate | Decision / evidence |
| --- | --- |
| OPT-1 | Review this specification and approve the new optical scope/constitution boundary, numerical criteria and budget. Only then write `plan.md` and `tasks.md`. |
| OPT-2 | Reuse existing engineering baseline; one bounded input-and-label alignment check (OPT-AC-10). No second full feasibility study. Stop if incompatible or unauthorized. |
| OPT-3 | Freeze protocol before fitting, verify disjoint eligible cohorts, fit on development only, freeze methods, then perform independent evaluation. Record the three possible quality outcomes. |
| OPT-4 | Review reproducibility, measured resource costs, safe local output and core isolation. Recommend retain for further investigation, consider integration, or reject. |
| OPT-5 | Deferred. Only a separate owner and supervisor approval, revised product scope, accepted operational costs, safe unavailable behaviour, applicable regression/CI/Sonar checks and a separate test-first integration plan can authorize application expansion. Deployment overhead is not established by this experiment. |

**Fallback:** if the optical scope is not approved or the alignment gate fails, consider a separate ClearSAR Sentinel-1 specification. ESA lists 3,154 annotated training RGB quicklooks with RFI boxes. Verify permitted use, access, clean maritime controls, acquisition independence and compatibility with DarkVessels' grayscale VV preview before proceeding. No parallel training or fallback implementation is authorized here.

**Owner review:** approve optical scope; proposed support, gain and false-flag thresholds; class/eligibility mapping; evaluation grid; inherited resource limits and workload-specific operational ceilings. Exact versions, resource estimates and implementation details belong to the subsequent technical plan. Neither a blocked check nor a negative result warrants changing frozen acceptance criteria after scoring.

## Source basis

- Project: `DarkVessels_ML_Forundersoegelse_v0.1.docx` (11 December), experimental `specs.md` v0.3 and `constitution.md` v0.2 (saved copies inspected); [RFI evidence index at d8d9009](https://github.com/mitanuriel/DarkVessels/blob/d8d9009/docs/experiments/ml-data-quality/evidence-index.md) (branch evidence index reviewed); owner handover of 12 December.
- The full branch `plan.md`, `logbook.md`, `maritime-heldout-comparison.json` and `data integration.svg` were not directly inspected for this draft. Their handover facts are carried forward; confirm exact guard values, raw results, remaining uncertainty and architectural intent before plan approval. The prior 7/7 validation result and preliminary MARIDA inventory/matches are handover-reported, not independently recomputed.
- [CloudSEN12+ dataset card](https://huggingface.co/datasets/tacofoundation/cloudsen12) and [Ai2 evaluation configurations](https://github.com/allenai/olmoearth_pretrain/blob/main/olmoearth_pretrain/evals/datasets/configs.py).
- [MARIDA data](https://source.coop/ntua/marida) and [processing/annotation paper](https://journals.plos.org/plosone/article?id=10.1371/journal.pone.0262247).
- [Copernicus Sentinel-2 L2A bands, units and masks](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S2L2A.html#available-bands-and-data); [ESA ClearSAR](https://challenges.philab.esa.int/portfolio/clearsar-track-1/).

Public documentation checked 12 December 2026. Candidate asset revisions, rights and actual pixel compatibility remain to be verified; no data acquisition, fitting or evaluation has been performed under this specification.
