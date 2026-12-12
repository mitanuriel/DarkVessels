# DarkVessels — ML Experiment Evidence Index

## Progress checkpoints

| Checkpoint | Status | Evidence or remaining work |
| --- | --- | --- |
| ML-0 · Preliminary feasibility investigation | Complete | Carried forward from the feasibility handover. |
| ML-1 · Constitution | Complete | [Constitution v0.2](constitution.md) |
| ML-1 · Experimental specification | Complete | [Specification v0.3](specs.md) |
| ML-1 · Technical plan | Complete | [Plan](plan.md) |
| ML-1 · Task backlog | Complete | [Tasks and acceptance criteria](tasks.md) |
| ML-2 · Local proof of concept | Complete | A labelled open-water RFI streak survived calibration and 2 × 2 masking. The local encoder repeated the same embedding. [Patch 201](offshore-positive-201.json) |
| ML-3 · Training and ML QA | Held-out comparison complete | The frozen comparison scored 23 water-only crops from two passes. The encoder head detected 0 of 11 labelled positives and the backscatter baseline detected 2 of 11. Both had zero false alarms across 12 negatives. [Held-out comparison](maritime-heldout-comparison.json) |
| ML-4 · Copernicus compatibility experiment | Complete | One bounded calibrated raster matched the requested acquisition and produced a repeatable embedding. [Compatibility log](logbook.md#ml-4--copernicus-numerical-compatibility) |
| ML-6 · Evaluation and integration decision | Complete for the evidence to date | Continue the isolated experiment. The frozen comparison found low recall in both methods and no benefit from adding the encoder head. [Updated decision](logbook.md#ml-run-2026-12-12-12--frozen-comparison-on-two-maritime-passes) |
| ML-5 · Optional application integration | Deferred | The recorded decision keeps the experiment on its feature branch. |

## Task evidence

| Task | Result | Evidence |
| --- | --- | --- |
| ML-T01 · ML-1 | Pass | [Plan](plan.md), [task traceability](tasks.md), pinned branch baseline. |
| ML-T02 · ML-2 | Pass | [Preflight and installed environment](logbook.md), [artifact and resource manifest](run.json). |
| ML-T03 · ML-2 | Pass for bounded development input | Label provenance and matching of the OpenSAR footprint to the original Copernicus acquisition passed. The uncalibrated archive TIFFs remain excluded. [Calibrated pilot](calibrated-pilot.json) · [patch 201](offshore-positive-201.json). |
| ML-T04 · ML-2 | Pass for fixtures and calibrated development crops | dB conversion and invalid input checks passed. Paired 2 × 2 masking excludes zero power and produced useful encoder input on the development crops. [VH zero-power audit](vh-zero-audit.json). |
| ML-T05 · ML-2 | Pass for labelled proof of concept | The labelled offshore streak remained visible under masking. The frozen encoder returned identical embeddings on repeat. [Patch 201](offshore-positive-201.json). |
| ML-T06 · ML-3 | Pass for development and held-out separation | The fitted and validation passes are disjoint from all four reserved evaluation passes. The added Baltic pass was reserved before acquisition or scoring. [Development split](maritime-development-split.json) · [Held-out addendum](maritime-heldout-addendum.json). |
| ML-T07 · ML-3 | Pass for development pilot | Fitted and hashed the head and baselines on four patches. The frozen encoder state hash was identical before and after the pilot. [Pilot results](maritime-development-pilot.json). |
| ML-T08 · ML-3 | Pass for the frozen evaluation procedure | Scored both fixed models on the same 23 held-out crops. Pooled F1 was 0.000 for the encoder head and 0.308 for the backscatter baseline. [Held-out comparison](maritime-heldout-comparison.json). |
| ML-T09 · ML-4 | Pass for single-input compatibility | Matched numerical raster, finite embedding, repeat check and qualified assessment. [ML-4 log](logbook.md) · [sanitised manifest](run.json). |
| ML-T10 · ML-6 | Pass | 513 core regression tests passed, with 82 skipped by the default profile. Decision is to continue separately. [ML-6 log](logbook.md). |

| Acceptance scenario | Observed outcome |
| --- | --- |
| ML-AC-01 | Pass. Pinned licence/version record, resource estimate and free-space check. |
| ML-AC-02 | Pass for annotation and acquisition provenance. The two development archives yielded 953 paired annotations and mask files. The contents of all 496 water-only masks agreed with their XML labels. The calibrated proof of concept matched its original GRD acquisition and projected the annotation footprint. |
| ML-AC-03 | Pass for offline rejection. Wrong band order, unsupported units, invalid shape, non-finite values and invalid masks were refused. |
| ML-AC-04 | Pass for the numerical fixture and calibrated OpenSAR rebuilds using paired 2 × 2 masking. |
| ML-AC-05 | Pass for labelled proof of concept. Patch 201 retained visible RFI and yielded a repeatable finite embedding. |
| ML-AC-06 | Pass for class support and separation by spacecraft and absolute orbit. Two evaluation passes met the frozen water-only and per-class minimums and stayed out of fitting and tuning. |
| ML-AC-07 | Pass for development. The head and baselines were fitted on the declared fitting passes and thresholds were selected only on the separate development validation pass. |
| ML-AC-08 | Pass for metric fixtures, development and held-out comparisons. The held-out report records pooled and per-pass scores, class counts, errors and limits. |
| ML-AC-09 | Pass for offline assessments and explicit unavailable output. |
| ML-AC-10 | Pass for one bounded compatibility check. Predictive quality remains unmeasured. |
| ML-AC-11 | Pass. Offline guards refused excess resources. The additional OpenSAR pair search stopped at the stream cap. |
| ML-AC-12 | Pass for the encoder follow-up. Both repeated embedding checks met the declared tolerance. |
| ML-AC-13 | Pass for the branch scope and default core regression profile. |
| ML-AC-14 | Pass. Recorded stage outcomes and recommendation to continue separately. |

The [calibrated OpenSAR follow-up](logbook.md#ml-run-2026-12-12-02--calibrated-opensar-pilot) confirmed source and footprint alignment for two development crops. Neither crop produced a complete paired 8 × 8 encoder token, and the positive interference remained visually inconclusive. The [pilot manifest](calibrated-pilot.json) records per-patch coverage, provenance and token counts.

The [VH zero-power audit](logbook.md#ml-run-2026-12-12-03--vh-zero-power-audit) passed numerical preprocessing and repeatability with 2 × 2 paired masking on the same development crops. Visibility in those two crops remained inconclusive. [Audit manifest](vh-zero-audit.json)

A [second positive development acquisition](logbook.md#ml-run-2026-12-12-04--alternate-positive-development-patch) retained 99.99% of covered annotation-touching tokens and passed encoder repeatability. Visual and local contrast checks were inconclusive for that inland diagnostic. [Patch 600 manifest](alternate-positive-600.json)

The [offshore follow-up](logbook.md#ml-run-2026-12-12-05--open-water-positive-patch) found a strong annotated North Sea streak that survived calibration and paired masking. Input and visibility passed for the single example. The subsequent [maritime label inventory](logbook.md#ml-run-2026-12-12-06--maritime-label-inventory) resolved the missing independent development passes at label level. [Patch 201 manifest](offshore-positive-201.json) · [Inventory manifest](maritime-development-inventory.json)

The [six-patch calibration check](logbook.md#ml-run-2026-12-12-07--six-patch-calibration-check) rebuilt all three pairs within budget and kept the test passes sealed. Two of the three positive crops have coverage or annotation issues that prevented the shortlist from clearing the training gate. [Per-patch results](maritime-shortlist-rebuild.json)

The [replacement positive check](logbook.md#ml-run-2026-12-12-08--replacement-positive-check) resolved the Baltic coverage issue and reproduced the Irish annotation mismatch across the remaining eligible positives. [Replacement results](maritime-replacement-check.json)

The [alternate pass check](maritime-alternate-pass.json) qualified the Gulf of Oman as an independent development validation pass. Four patches from the verified North Sea and Baltic passes form the initial fitting cohort. [Frozen development split](maritime-development-split.json)

The [development pilot](maritime-development-pilot.json) produced a locally fitted head, unchanged encoder weights and a baseline comparison on the screened validation pass. Validation scores reflect the same examples used for threshold selection. They provide no held-out performance estimate. [Pilot and limitations](logbook.md#ml-run-2026-12-12-10--development-pilot-fit)

The [held-out protocol](maritime-heldout-protocol.json) was versioned before the eligibility check. That check returned one water-only pass, below the frozen two-pass minimum. It opened the test label archive for eligibility only. The test scenes remain out of fitting and tuning. [Held-out screening log](logbook.md#ml-run-2026-12-12-11--held-out-eligibility)

The [held-out addendum](maritime-heldout-addendum.json) reserved an unused Baltic pass. The completed [frozen comparison](maritime-heldout-comparison.json) applied both models to the same 23 qualified crops with unchanged fitted artifacts, thresholds and preprocessing. Both methods had low recall, and optional application integration stays deferred.
