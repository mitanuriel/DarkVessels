# DarkVessels — ML Data Quality Experiment Tasks

**Version 0.1 · ML-1 · 12 December 2026**

Basis — [experiment constitution v0.2](constitution.md), [specification v0.3](specs.md) and [technical plan](plan.md). Status and evidence live in the [experiment logbook](logbook.md) and [evidence index](evidence-index.md).

| ID | Gate / priority | Dependencies | Acceptance and definition of done | Requirements / scenarios |
| --- | --- | --- | --- | --- |
| ML-T01 | ML-1 / P0 | Constitution and specification | Verify the pinned checkout and plan, cover every scenario, and record the owner's decision to proceed through ML-6. | ML-QR-01, ML-QR-08 |
| ML-T02 | ML-2 / P0 | ML-T01 | Record licence, immutable revisions, arm64 environment, disk allowance, free-space/RAM/time bounds and cleanup. Prove refusal with an offline test before real acquisition. | ML-FR-01, ML-FR-09 · ML-AC-01, ML-AC-11 |
| ML-T03 | ML-2 / P0 | ML-T02 | Test valid and ambiguous scene/label metadata and reject unsupported raster inputs. Audit real annotations, select development scenes and check that the bounded archive is accessible. | ML-FR-02, ML-FR-03 · ML-AC-02, ML-AC-03 |
| ML-T04 | ML-2 / P0 | ML-T03 | Compare preprocessing with a numerical fixture. Check qualified assessment outcomes with stub scores and errors. Freeze units, band order, shape, masks and validity rules before encoding. | ML-FR-03, ML-FR-07 · ML-AC-04, ML-AC-09 |
| ML-T05 | ML-2 / P0 | ML-T04 | Load the pinned local encoder, produce an expected finite embedding from one compatible real sample and repeat within the declared tolerance. Record limits, timings and versions. | ML-FR-04, ML-FR-09 · ML-AC-05, ML-AC-12 |
| ML-T06 | ML-3 / P0 | ML-T03, ML-T05 | Prove split isolation with fixtures, then check original scene groups, class support, excluded debug scenes and data budget. Freeze the evaluation protocol before opening held-out imagery. | ML-FR-05, ML-FR-06 · ML-AC-06 |
| ML-T07 | ML-3 / P0 | ML-T06 | Fit and version a binary head and baselines from training data. Check encoder weights are unchanged and use validation for threshold/selection. | ML-FR-05 · ML-AC-07 |
| ML-T08 | ML-3 / P0 | ML-T07 for real evaluation | Verify metrics with a known prediction fixture. Compare both approaches on the same held-out scenes and record precision, recall, F1, confusion matrix, support, errors and limitations. | ML-FR-06 · ML-AC-08 |
| ML-T09 | ML-4 / P0 | ML-T04, approved live bounds, credentials and compatible local model path | Check a bounded numerical Copernicus raster separately, with provenance, input validation, timing and outcome or blocker. Unlabelled input is compatibility evidence. | ML-FR-08 · ML-AC-10 |
| ML-T10 | ML-6 / P0 | Outcomes from ML-T02–ML-T09 | Review immutable inputs, repeat evidence, resource measurements, the core diff and relevant offline regressions. Record each outcome and the evidence-based integration decision. | ML-FR-09 · ML-AC-12, ML-AC-13, ML-AC-14 |

| Quality requirement | Tasks |
| --- | --- |
| ML-QR-01 deterministic tests and traceability | ML-T01, ML-T03, ML-T04, ML-T06, ML-T08, ML-T10 |
| ML-QR-02 input and label integrity | ML-T03, ML-T04, ML-T06, ML-T09 |
| ML-QR-03 independent scene groups | ML-T06, ML-T07 |
| ML-QR-04 frozen evaluation protocol | ML-T06, ML-T07, ML-T08 |
| ML-QR-05 reproducibility | ML-T02, ML-T04, ML-T05, ML-T07, ML-T10 |
| ML-QR-06 resource limits | ML-T02, ML-T03, ML-T05, ML-T06, ML-T07, ML-T09 |
| ML-QR-07 resource measurements | ML-T05, ML-T07, ML-T09, ML-T10 |
| ML-QR-08 core regression and isolation | ML-T01, ML-T10 |
| ML-QR-09 safe access and failure handling | ML-T02, ML-T03, ML-T04, ML-T09, ML-T10 |
| ML-QR-10 qualified evidence and limitations | ML-T05, ML-T08, ML-T09, ML-T10 |

Write deterministic fixture checks first, then make them pass and keep them offline. Run real data, real checkpoint and live Copernicus as separate opt-in checks. Each task records `pass`, `fail`, `blocked` or `not run` with a safe evidence link. At ML-6 recommend integration, more investigation or rejection. ML-5 requires a separate decision and is outside this run.
