# DarkVessels — ML Experiment Constitution

**Version:** 0.2 | Draft for review | Local experiment only

## 1. Scope and approval

- Assess potential RFI in Sentinel-1 imagery; no vessel detection, AIS, image restoration, automatic rejection or Sentinel-2.
- Keep the approved core application unchanged. Use an isolated experimental branch after owner approval. No merge, deployment, CI/CD changes or cloud provisioning without separate approval and supervisor clarification.
- Use only artifacts with documented permission for the intended use. Stop if licensing is unresolved.

## 2. AI Spec-Driven Development

- Follow `specs.md` → `plan.md` → `tasks.md` → implementation → verification → review.
- Maintain stable IDs and traceability: requirement → acceptance scenario → task → test/experiment → evidence.
- Resolve ambiguities with the owner. Change requirements only for approved changes in intent, never to accommodate faulty code or disappointing results.
- Deliver small, reviewable slices. Prefer simple solutions and minimal dependencies.

## 3. Testing and quality

| Discipline | Principle |
| --- | --- |
| Software QA | Red–Green–Refactor; offline, deterministic unit/component/integration tests using small fixtures and replaceable boundaries. Test failure paths. |
| Data QA | Verify provenance, integrity, annotations, bands, units, shapes and masks; use consistent preprocessing for training and inference. |
| ML QA | Compare predictions with independent labelled scenes and a simpler baseline; report precision, recall, F1, confusion matrix, class support and errors. |

- Write acceptance scenarios and failing deterministic tests before production code.
- Separate real-model, dataset and opt-in Copernicus checks from default credential-free tests.
- Split by scene/group before fitting; exclude debugging samples from the final test set. Freeze metrics, threshold, baseline and minimum evidence before final evaluation. Never tune on test data.
- A passing software test does not prove model accuracy; a good model score does not prove software reliability. Predictions are not ground truth.

## 4. Resource limits

- Local M1/16 GB; CPU and small batches initially; frozen encoder. No bulk dataset or full foundation-model training.
- Provisional 5 GB peak additional storage, including dependencies, archives, extraction, caches and outputs. Approve free-space reserve, RAM limit and time box in the plan.
- Check before downloading; stop if limits cannot be met. Clean only approved experiment-owned files. No deletion of existing files or volumes.
- Defer cloud sizing to measured integration needs; combined ceiling 176 DKK/month including VAT.

## 5. Evidence and security

- Version code, model/data revisions, sample IDs, splits, preprocessing, dependencies, seeds, training settings and evaluation protocol; record artifact hashes where practical.
- Keep secrets, restricted artifacts, datasets, environments and large outputs out of Git. Bound file/network operations; approve live requests explicitly.
- Record measurements, failures and limitations in the logbook/evidence index. Separate plans, observations and interpretations.
- Ready: approved scope, acceptance criteria, dependencies and limits. Done: relevant checks pass, evidence is linked and owner review is complete. A blocker is not a passed test.
- Permanent integration requires a separate scope decision, core regression checks, applicable CI/Sonar gates and the existing PR delivery routine.
