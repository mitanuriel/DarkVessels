# DarkVessels — Optical Data Quality Experiment Constitution

**Version 0.1 · OPT-1 · Draft for owner review · 12 December 2026**

Basis — the owner-approved [optical specification v0.1](specs.md) and the [RFI constitution v0.2](../ml-data-quality/constitution.md).

## 1. Scope and approval

- Evaluate Sentinel-2 L2A cloud and cloud-shadow segmentation as a local, optional QA assessment. Limit the experiment to one bounded input/label-alignment check, CloudSEN12+ development, a frozen Nano encoder with a lightweight spatial head, independent MARIDA evaluation if eligible, SCL and CLD comparison, repeatability, resource measurement and a recommendation.
- Keep experimental work on `feature/ml-optical-quality-experiment`, based on `d8d9009` from `feature/ml-data-quality-experiment`. Preserve the original RFI specifications, implementation, evidence and reserved evaluation passes. Keep DarkVessels core source, data, configuration, CI/CD and deployment untouched.
- The specification excludes cloud provisioning, automatic data rejection, vessel detection, AIS, image restoration, full-model training or fine-tuning, and a second RFI experiment. Keep the experiment isolated from `develop` and `main`.

## 2. AI Spec-Driven Development

- Follow `specs.md` → `plan.md` → `tasks.md` → implementation → verification → review. This delivery covers OPT-1 documentation and owner review. Task decomposition and implementation follow owner review. Acquisition and fitting remain subject to the applicable approval and evidence gates.
- Use `specs.md` v0.1 as the source of truth for scope, identifiers and acceptance criteria. The owner's approval authorizes planning for the optical scope. Carry wording marked proposed or pending in the specification to review where a decision still needs to be recorded.
- Maintain requirement → acceptance scenario → task → check → evidence traceability. Keep tasks small and reviewable. Record ambiguities and requested requirement changes for owner decision. Preserve frozen criteria when reporting disappointing, incomplete or blocked results.

## 3. Testing and quality

| Discipline | Principle |
| --- | --- |
| Software QA | Use Red–Green–Refactor, deterministic offline fixtures and replaceable raster, encoder, acquisition and assessment boundaries. Exercise rejection, unavailability and safe-stop paths. Keep credentials, network access, datasets and checkpoints out of default tests. |
| Data QA | Verify identity and provenance of the original acquisition, raster geometry and registration, reflectance units, ordered bands, normalization, masks and annotation semantics. Distinguish invalid data, ambiguous labels and verified clear-water negatives. Keep padding and no-label pixels outside the scored population. |
| ML QA | Split by acquisition/pass before fitting and keep related tiles, patches and ROIs together. Exclude debugging acquisitions from held-out scoring. Freeze the protocol before fitting and fitted methods before scoring. Compare ML, SCL and CLD against independent labels on their applicable targets using the declared common population, support floors and decision criteria. |

- Keep the encoder frozen and verify the encoder hash before and after head fitting. Preserve spatial feature positions through segmentation and map masks to the declared grid.
- Record availability, retention, invalid portions and scope of evidence. A failed or unsupported result produces an explicit unavailable outcome. Report software checks, data eligibility and predictive evidence independently.
- Keep opt-in Copernicus access and the single non-scoring alignment check separate from default tests and predictive evaluation. Block use when access, rights, alignment or approved limits cannot be established.

## 4. Resource limits

- Use local M1/16 GB, CPU and small batches. Enforce the hard 5 GB peak additional storage ceiling, including dependencies, archives, caches, extraction, temporary files and outputs. Budget for concurrent allocations and in-flight work. Full dataset downloads are outside the approved scope.
- Recover and apply the inherited free-space, RAM, time, stream/download and live-request guards. Record exact limits in the plan for review before selecting assets. Keep the 5 GB ceiling in force. Obtain an owner decision on workload-specific operational ceilings before fitting.
- Check headroom before any approved acquisition or installation and monitor during the run. Stop safely at a guard. Cleanup covers only approved optical experiment-owned files.

## 5. Evidence and security

- Verify permitted academic maritime use of each dataset, checkpoint, dependency and derivative before use. Pin revisions and keep secrets, restricted artifacts, data, environments and large outputs out of Git. Require explicit approval for each bounded live request scope.
- Record code and artifact revisions, sample IDs, acquisition groups, splits, hashes where feasible, settings, dependencies, seeds, preprocessing, masks and tolerances. Record results, measured resource costs, failures, exclusions and limitations in the evidence trail.
- Preserve the local assessment statuses and meanings in specification §6. Report assessed coverage and safe reasons for unavailable portions. A no-flag result describes the assessed pixels under the frozen rule. The experiment leaves acquisition, orders and data intact.
- Close each gate with owner review and traceable evidence of pass, fail, blocked or not run. Keep observations and uncertainty distinct from hypotheses. OPT-5 remains deferred to separate owner and supervisor approval and the conditions in specification §7.
