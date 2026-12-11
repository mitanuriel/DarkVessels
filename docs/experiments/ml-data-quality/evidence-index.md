# DarkVessels — ML Experiment Evidence Index

| Task | Result | Evidence |
| --- | --- | --- |
| ML-T01 · ML-1 | Pass | [Plan](plan.md), [task traceability](tasks.md), pinned branch baseline. |
| ML-T02 · ML-2 | Pass | [Preflight and installed environment](logbook.md), [artifact and resource manifest](run.json). |
| ML-T03 · ML-2 | Blocked for calibrated OpenSAR input | XML/mask pairing and acquisition grouping passed. Two matched GRD pairs failed provenance of numerical units and spacing. [ML-2 log](logbook.md) · [manifest](run.json). |
| ML-T04 · ML-2 | Pass for numerical fixtures | Reference dB conversion, token masking, unavailable decisions, and the documented numerical Copernicus contract passed. OpenSAR contract remains unresolved. [ML-2 log](logbook.md). |
| ML-T05 · ML-2 | Blocked for the labelled sample | Real checkpoint passed the synthetic fixture and separate live numerical check. No labelled OpenSAR sample passed input validation. [ML-2 and ML-4 log](logbook.md). |
| ML-T06 · ML-3 | Blocked | Candidate acquisition groups and class support checked at label level. Calibrated training/evaluation inputs unavailable. [ML-3 log](logbook.md). |
| ML-T07 · ML-3 | Not run | Training inputs did not pass the contract. [ML-3 log](logbook.md). |
| ML-T08 · ML-3 | Not run for real data | Offline metric fixtures passed. The real classifier and baselines were not scored. [ML-2 and ML-3 log](logbook.md). |
| ML-T09 · ML-4 | Pass for single-input compatibility | Matched numerical raster, finite embedding, repeat check and qualified assessment. [ML-4 log](logbook.md) · [sanitised manifest](run.json). |
| ML-T10 · ML-6 | Pass | 513 core regression tests passed, with 82 skipped by the default profile. Decision is to continue separately. [ML-6 log](logbook.md). |

| Acceptance scenario | Observed outcome |
| --- | --- |
| ML-AC-01 | Pass. Pinned licence/version record, resource estimate and free-space check. |
| ML-AC-02 | Pass for annotation and acquisition provenance. Label and mask filenames matched in 223 examples. The GRD calibration contract was blocked independently. |
| ML-AC-03 | Pass for offline rejection. Wrong band order, unsupported units, invalid shape, non-finite values and invalid masks were refused. |
| ML-AC-04 | Pass for the numerical fixture and documented Copernicus input. Equivalent OpenSAR preprocessing could not be established. |
| ML-AC-05 | Blocked for labelled OpenSAR. Real encoder feasibility passed on synthetic and separate live numerical input. |
| ML-AC-06 | Pass at label level for the proposed grouping. The two training-candidate acquisitions, one validation-candidate acquisition and three test acquisitions were disjoint by source product ID. A final model split was not opened. |
| ML-AC-07 | Not run. No calibrated training input passed validation. |
| ML-AC-08 | Pass for metric fixtures. Real comparison not run. |
| ML-AC-09 | Pass for offline assessments and explicit unavailable output. |
| ML-AC-10 | Pass for one bounded compatibility check. Predictive quality remains unmeasured. |
| ML-AC-11 | Pass. Offline guards refused excess resources. The additional OpenSAR pair search stopped at the stream cap. |
| ML-AC-12 | Pass for the encoder follow-up. Both repeated embedding checks met the declared tolerance. |
| ML-AC-13 | Pass for the branch scope and default core regression profile. |
| ML-AC-14 | Pass. Recorded stage outcomes and recommendation to continue separately. |

The [calibrated OpenSAR follow-up](logbook.md#ml-run-2026-12-12-02--calibrated-opensar-pilot) confirmed source and footprint alignment for two development crops. ML-T03 and ML-T06 remain blocked for trainable inputs. Neither crop produced a complete paired encoder token, and the positive interference remained visually inconclusive. The [pilot manifest](calibrated-pilot.json) records per-patch coverage, provenance and token counts.

The [VH zero-power audit](logbook.md#ml-run-2026-12-12-03--vh-zero-power-audit) passed numerical preprocessing and repeatability with 2 × 2 paired masking on the same development crops. ML-T06–ML-T08 remain blocked or not run because evidence of visible RFI after processing remains inconclusive. [Audit manifest](vh-zero-audit.json)

A [second positive development acquisition](logbook.md#ml-run-2026-12-12-04--alternate-positive-development-patch) retained 99.99% of covered annotation-touching tokens and passed encoder repeatability. Visual and local contrast checks remained inconclusive. ML-T06–ML-T08 keep their recorded statuses. [Patch 600 manifest](alternate-positive-600.json)

The [offshore follow-up](logbook.md#ml-run-2026-12-12-05--open-water-positive-patch) found a strong annotated North Sea streak that survived calibration and paired masking. Input and visibility passed for the single example. ML-T06 remains blocked because the water-only development patches span a single acquisition. [Patch 201 manifest](offshore-positive-201.json)
