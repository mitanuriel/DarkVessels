# DarkVessels — Optical Data Quality Experiment Tasks

**Version 0.1 · OPT-1 closed · Owner approved · 12 December 2026**

Basis — the [approved optical specification v0.1](specs.md), [approved optical constitution v0.1](constitution.md) and [technical plan v0.1](plan.md), conditionally approved for task decomposition. The owner approved the development support floors, aggregate budget and CLD selection rule. The operating limits remain provisional until the post-compatibility, pre-fit decision. Implementation authorization covers offline OPT-T01–OPT-T09.

## 1. Approved decisions and provisional operating limits

### Minimum development support

Count independent acquisition groups using the original acquisition/pass and the split rules in specification §4. Use one group for aliases, overlapping patches or tiles, and related ROIs that could leak information across splits. Deduplicate overlapping pixels on the common development grid. Apply the source validity, reference-label and padding masks before counting support.

| Development split | Minimum eligible independent groups | Minimum support for each of the four source classes |
| --- | ---: | --- |
| CloudSEN12+ training | 12 | At least 6 groups per class, with at least 256 eligible reference pixels of that class per counted group. |
| CloudSEN12+ validation | 8 | At least 5 groups per class, with at least 128 eligible reference pixels of that class per counted group. |

Apply the class floors separately to clear, thick cloud, thin cloud and shadow. A group can count toward several class floors within its assigned split. The overall floors require at least 20 distinct development groups. Reserve the non-scoring alignment/debug acquisition outside these development counts and outside MARIDA. Audit the validation counts with acquisition-matched comparator coverage for the declared population. Publish counts and retention by group and class before fitting, with exclusion reasons and sample IDs. Select the bounded cohort using predeclared metadata and label eligibility only. Score-based replacement of groups is outside the protocol.

These are the approved pilot development floors. They spread training and threshold selection across separate acquisitions and require repeated support for all four labels. They do not establish population reliability. The specification's independent MARIDA floors and decision criteria apply as written. If the development floors or required validation coverage cannot be met within budget, record a blocker and return to owner review before fitting.

### Aggregate experimental budget

Approved caps for the entire optical experiment, in addition to the inherited per-run limits in [plan §2](plan.md#2-preflight-and-resource-limits).

| Meter | Proposed cumulative cap | What to count |
| --- | --- | --- |
| Active experiment execution | 8 hours cumulative elapsed execution | Time each run from launch to exit, including artifact preparation, transfers, processing, failed or aborted runs, fitting, scoring, tests and benchmark reruns. Sum run durations. Record training time separately. Owner-review waiting time is outside this meter. |
| Inbound transfer | 3.0 GB decimal (3,000,000,000 bytes) | All response-body bytes read for the experiment, including dependencies, checkpoint, metadata, data and labels, partial transfers and retries. Count transferred archives at their full transferred size. Track expanded scan bytes and peak disk independently. |
| Selected data | Up to 32 CloudSEN12+ development patches and 24 MARIDA candidate patches | Count unique patches for which imagery is requested or opened, including ineligible imagery and replacements. Reserve one separate non-scoring compatibility crop. Metadata and label screening is subject to the time, transfer and request caps. |
| Network attempts | Up to 250 total outbound request attempts, including at most 36 Copernicus Process attempts | Allow up to 1 Process attempt for compatibility, 12 for development and 23 for independent evaluation. Failures, retries, redirects, artifact requests and token/catalogue requests count toward the overall attempt limit. Each approved live request scope also sets explicit token, catalogue, response-byte and timeout limits. The compatibility check keeps the inherited limits and zero automatic retries. |

Start the ledger before the first approved experimental run. Record planned and consumed time, bytes, patches and attempts by stage and keep the ledger across runs. Check each next operation against the remaining budget and the per-run guards, including the 5 GB hard peak disk ceiling, 25 GiB reserve, 4 GiB process-tree RAM ceiling and 30-minute run limit. Verify bounded access from artifact metadata before acquisition. Refuse an operation whose worst-case reservation exceeds the remaining budget or cannot be bounded. A cumulative cap is a maximum, and each live scope still requires explicit approval. When a cap prevents minimum support or required coverage, stop and record the affected gate as blocked. Apply the specification's `insufficient_evidence` outcome when the independent comparison lacks the required support or coverage.

### CLD threshold selection

Use the frozen CloudSEN12+ development validation manifest and common grid. Before fitting, freeze the grid and CLD resampling rule, the eligible labelled population, and the algorithm below. Bind every CLD layer to the same original acquisition as the reference and verify coverage over the predeclared validation population. A missing, non-finite or out-of-range CLD result is unavailable. Required validation coverage shortfalls block selection. They do not shrink the population.

1. Map thick and thin cloud to cloud positives. Use explicitly labelled clear and shadow as non-cloud for this cloud-only objective. Omit ambiguous, unlabelled, invalid-data and padding pixels under the frozen mask.
2. On the 0–100 percent scale, enumerate integer thresholds from 0 through 100 inclusive. Flag cloud where `CLD >= threshold`. Use the resampled values as defined by the grid contract.
3. For each threshold compute cloud recall per acquisition with eligible cloud support and false-cloud-flag rate per acquisition with eligible non-cloud support. Average each rate equally across its supported acquisitions. The objective is acquisition-macro balanced accuracy, calculated as `(macro recall + 1 - macro false-cloud-flag rate) / 2`. Keep the group sets fixed across candidates and require both denominators to be defined.
4. Choose the maximum objective, then the lower macro false-cloud-flag rate on ties, then the higher threshold if still tied. Compare exact count-derived ratios for selection and round only for reporting.
5. Save the validation manifest and grid hashes, eligible support and per-group counts, all candidate objectives, the winning threshold and the tie-break record. Freeze the selected threshold before held-out scoring. MARIDA and the compatibility crop do not enter selection. The final false-flag rule on verified clear water remains the rule in specification §4.1.

### Operational acceptance after compatibility and before fitting

Use the single OPT-2 compatibility check to record observed input size, timing, CPU time, peak process-tree memory and disk footprint. At the OPT-3 pre-fit review, use that evidence to confirm the representative workload and approve numerical limits. The following limits are proposed starting values for that decision.

| Meter | Proposed acceptance limit |
| --- | --- |
| End-to-end ML latency | p95 ≤ 15 s cold and ≤ 3 s warm. |
| Incremental ML elapsed time versus SCL | p95 of paired ML minus SCL elapsed times ≤ 12 s cold and ≤ 2 s warm. Report CLD cloud-only costs separately. |
| ML process-tree CPU time | p95 ≤ 12 CPU-seconds cold and ≤ 3 CPU-seconds warm, summed across the assessment process tree. Report CPU utilization and the paired differences. |
| ML peak resident memory | Maximum measured process-tree RSS ≤ 1.5 GiB across the measured repetitions. |
| Storage and execution | Peak additional disk ≤ 5,000,000,000 bytes and compliance with all inherited and approved aggregate guards. |

Proposed representative workload is one acquisition per assessment, batch size one, on the M1/16 GB CPU with at most two threads. Use one fixed 256 × 256 reference-grid crop at the owner-approved resolution, or a smaller representative shape approved after OPT-2 if the verified input contract requires it. Freeze the fixture before fitting, outside the held-out cohort. Record its ID, input bytes, band/layer set, environment, CPU configuration and instrumentation. Use equivalent co-registered local inputs and outputs for each method's supported targets. Time from local input read through serialization of the qualified assessment, including method-specific preprocessing and model load for cold runs. Record acquisition and shared upstream costs separately.

Run at least 20 paired cold repetitions and 20 paired warm repetitions per method on the same workload. Use a fresh process for each cold run, record filesystem cache conditions, and use one unmeasured warmup per resident warm method process. Use a fixed counterbalanced method order and one CPU workload at a time. Report the median and nearest-rank p95 with sample counts, all failures and retries, and peak disk and memory. Record each failed or unavailable attempt with its elapsed time and cause. It cannot count as a successful repetition or improve latency acceptance, even if a replacement succeeds. Accept operational cost only if the required runs complete, all approved limits pass, and the owner reviews the measurements. A measured limit breach fails operational acceptance. Incomplete measurements leave cost unknown. The compatibility check informs the limits. The paired assessment of frozen methods supplies the later acceptance evidence.

## 2. Approval and execution gates

| Gate | Decision and release condition |
| --- | --- |
| OPT-1 task review | Owner reviews this backlog, the development floors, aggregate budget and CLD rule. Record the decision and scope of any subsequent implementation authorization before beginning a TDD slice. A task review submission does not authorize implementation, acquisition or fitting. |
| OPT-2 preflight and alignment | Record terms, pins, budget and verified access. Submit the exact live request and independent non-scoring reference for explicit owner approval. Complete the single alignment check or record its blocker. Owner reviews the evidence before further access or fitting. |
| OPT-3 pre-fit | Review the development support and independent eligibility audit, leakage controls and rights. Freeze the protocol, including mappings, support, selection rules, metrics and applicable specification criteria. Approve the representative workload and numerical operating limits after OPT-2 and before fitting. Approve bounded cohort access separately from the one OPT-2 request. |
| OPT-3 before scoring | Verify head, encoder and threshold hashes, frozen protocol, eligible cohort and sealed test split. Record release to score the held-out cohort. Restrict MARIDA imagery and labels to declared eligibility checks and scoring, with no debugging or tuning. |
| OPT-4 result review | Review procedure, quality outcome, measured costs, reproducibility, safe output, isolation and the recommendation. OPT-5 remains deferred under specification §7. |

## 3. Independently verifiable slices

For every software slice, write a deterministic failing check first, make it pass and refactor with it green. Default tests use small offline fixtures and stubs, with no real checkpoints, credentials or network. Run real-input and live checks separately behind their approval gates. Review and execution slices record the stated evidence and consume earlier green fixture checks.

| Slice | Depends on | Acceptance check and evidence |
| --- | --- | --- |
| OPT-T01 · Review and pin scope | Approved specification and constitution, conditionally approved plan | Confirm task traceability and the isolated branch baseline. Record the owner decision on this draft and the status of each proposal. Evidence: review record, branch diff and pinned revisions. |
| OPT-T02 · Resource guards and preflight | OPT-T01 | Given a projected operation over a per-run or cumulative bound, refuse before transfer or writing. Given an in-flight reservation that would cross a guard, stop safely before exceeding it and preserve unrelated files. Review pins, terms, headroom and access estimates. Evidence: red/green guard tests, resource ledger and preflight manifest or blocker. |
| OPT-T03 · Provenance and label eligibility | OPT-T01 | Given labelled fixtures, accept only the documented acquisition, valid grid and explicit vocabulary. Exclude ambiguous/unlabelled pixels and reject missing provenance. Evidence: expected labels and masks, provenance/join fixtures and red/green results. |
| OPT-T04 · Numerical and spatial input contract | OPT-T03 | With known-answer reflectance, grid and mask fixtures, verify band order including B09, scaling, normalization, categorical mapping, padding and mask alignment. Refuse invalid bands/units, shape, masks, non-finite values or zero valid pixels before encoding. Evidence: fixtures, expected outputs, declared tolerances and encoder-spy results. |
| OPT-T05 · Spatial encoder boundary | OPT-T04 | Given a stub encoder with known token locations, recover finite features and aligned segmentation shape and reject incompatible outputs. Verify frozen-encoder settings at the adapter boundary. Evidence: red/green spatial fixtures and versioned input/output contract. The real checkpoint check is in OPT-T10. |
| OPT-T06 · Qualified assessment | OPT-T04 | Given valid masks, mixed coverage or a method failure, return the applicable specification §6 status, aligned masks, provenance, coverage and safe reasons. Unavailable pixels remain explicit and there are no order or data mutations. Evidence: output-contract fixtures and red/green results. |
| OPT-T07 · Grouping and support audit | OPT-T03 | Fixtures reject acquisition aliases, overlaps and related ROIs crossing splits, debug acquisitions in scoring, duplicate pixels and too few independent groups despite large pixel counts. Verify training/validation floors separately from independent MARIDA eligibility. Evidence: red/green split tests and group-manifest schema. |
| OPT-T08 · Provider mappings and selector fixtures | OPT-T03, OPT-T04 | SCL fixtures cover 0/1, 3, 7 and 8/9/10. CLD fixtures cover boundary values, the inclusive threshold, group weighting, tie-breaking, unavailable coverage, and a defined failure when support is missing. Verify that only validation inputs reach the selector. Evidence: hand-calculated comparator truth tables, candidate scores and red/green results. |
| OPT-T09 · Scoring fixtures | OPT-T06, OPT-T07, OPT-T08 | Given known masks and method failures on a common eligible population, reproduce per-group and pooled results, undefined cases, support/retention, availability-aware recall and decision rules. Confirm that method failure cannot improve eligibility or produce a pass. Evidence: hand-calculated expected results, threshold/comparator edge cases and red/green checks. |
| OPT-T10 · Single bounded alignment and spatial smoke check | OPT-T02, OPT-T04, OPT-T05, OPT-2 exact request approval | On one approved non-scoring crop, verify identity, B09 and units, registered labels, grid, SCL, CLD and dataMask, compatible spatial output and repeatability within predeclared check tolerances. Record resource observations and exclude the debug acquisition. Evidence: request approval, sanitized provenance, fixed numerical/visual alignment checks, finite output, repeat measurements and blocker or outcome. |
| OPT-T11 · Cohort and coverage audit | OPT-T02, OPT-T07, OPT-T08, OPT-T10, explicit bounded cohort access approval | Demonstrate CloudSEN12+ training and validation floors and matched validation comparator coverage. Audit MARIDA provenance, group separation, exact product/label registration, explicit target labels, independently verified clear water and common eligible support. Limit held-out access to documented eligibility inputs/checks and keep imagery sealed from model development. Evidence: versioned split and eligibility manifests, group/class counts, exclusions, coverage and resource ledger. |
| OPT-T12 · Pre-fit protocol and cost limit freeze | OPT-T09, OPT-T10, OPT-T11 | At OPT-3 pre-fit review, confirm all conditions, including support, exact masks and mappings, tuning and selection rules, metrics and approved specification criteria. Freeze the workload, latency/CPU/memory limits and repeatability tolerances after reviewing OPT-2 evidence. Evidence: versioned protocol and owner decision with numerical limits, or a recorded blocker. |
| OPT-T13 · Select and freeze CLD threshold | OPT-T08, OPT-T12 | Execute the frozen procedure on the declared validation split only. Reproduce the winner and record all candidates and support. Evidence: selection report, grid/manifest hashes, result and a repeat check or blocker. |
| OPT-T14 · Fit the lightweight spatial head | OPT-T05, OPT-T12 | First exercise the fit boundary with an offline stub and verify it rejects test and validation rows for fitting. In the approved run fit the four-class head on training groups and use validation for selection only. Verify unchanged encoder state hashes. Evidence: fixture results, seeds, settings, versioned head hash, selected ML rule and separate training time/resources. |
| OPT-T15 · Freeze and release held-out scoring | OPT-T13, OPT-T14 | At the OPT-3 scoring release, confirm immutable head, encoder, thresholds, protocol and eligibility manifest, with held-out data outside all selection. Evidence: linked hashes, sign-off and exclusions record. |
| OPT-T16 · Paired independent comparison | OPT-T09, OPT-T15 | Apply frozen methods to the eligible held-out acquisitions on the same grid. Report per-acquisition and pooled quality, supports, retention, availability, paired differences, uncertainty and the specification outcome. Evidence: scored manifest, metrics, errors and limitations or documented evidence shortfall. |
| OPT-T17 · Operational benchmark | OPT-T06, OPT-T15 | Execute the frozen paired workload, account for shared and ML-only costs and compare measured values with the approved operating limits. Evidence: raw repetition and resource ledger, failures, retries, metric calculations, dependency/version cost and operational implications. |
| OPT-T18 · Repeatability and core regression | OPT-T10, OPT-T16, OPT-T17, or their recorded blockers | Recover pinned inputs/settings and repeat the designated permitted sample within remaining budget. Compare results with approved tolerances. Verify the pinned core diff and applicable default offline regressions. Evidence: manifest reconstruction, repeat deltas, executed/failed/skipped checks and scope diff. |
| OPT-T19 · Final evidence review | OPT-T16, OPT-T17, OPT-T18 outcomes | Record pass, fail, blocked or not run by stage, the quality outcome, costs, limitations and a justified recommendation. Evidence: logbook, evidence index and owner review. |

## 4. Traceability to the approved specification

The user-story links for `OPT-US-01`–`OPT-US-04` and the acceptance wording remain in [specification §§2 and 5](specs.md). Each row carries the requirement links for its acceptance scenario and identifies the slices that provide its planned checks and evidence.

| Acceptance scenario | Functional and quality requirements | Tasks |
| --- | --- | --- |
| OPT-AC-01 | OPT-FR-01 · OPT-QR-06, OPT-QR-09 | OPT-T01, OPT-T02 |
| OPT-AC-02 | OPT-FR-02, OPT-FR-03 · OPT-QR-01, OPT-QR-02 | OPT-T03, OPT-T11 |
| OPT-AC-03 | OPT-FR-03, OPT-FR-07 · OPT-QR-01, OPT-QR-02, OPT-QR-09 | OPT-T04, OPT-T06 |
| OPT-AC-04 | OPT-FR-03 · OPT-QR-01, OPT-QR-02, OPT-QR-05 | OPT-T04, OPT-T05, OPT-T10 |
| OPT-AC-05 | OPT-FR-04 · OPT-QR-05, OPT-QR-06, OPT-QR-07 | OPT-T05, OPT-T10 |
| OPT-AC-06 | OPT-FR-02, OPT-FR-05, OPT-FR-06 · OPT-QR-03, OPT-QR-04 | OPT-T07, OPT-T11, OPT-T12, OPT-T15 |
| OPT-AC-07 | OPT-FR-05 · OPT-QR-03, OPT-QR-04, OPT-QR-05, OPT-QR-06 | OPT-T13, OPT-T14, OPT-T15 |
| OPT-AC-08 | OPT-FR-06 · OPT-QR-01, OPT-QR-04, OPT-QR-10 | OPT-T08, OPT-T09, OPT-T16 |
| OPT-AC-09 | OPT-FR-07 · OPT-QR-01, OPT-QR-09, OPT-QR-10 | OPT-T06 |
| OPT-AC-10 | OPT-FR-03, OPT-FR-08 · OPT-QR-02, OPT-QR-06, OPT-QR-09, OPT-QR-10 | OPT-T10 |
| OPT-AC-11 | OPT-FR-01, OPT-FR-09 · OPT-QR-06, OPT-QR-07, OPT-QR-09 | OPT-T02, OPT-T12, OPT-T17 |
| OPT-AC-12 | OPT-FR-04, OPT-FR-09 · OPT-QR-05, OPT-QR-07, OPT-QR-10 | OPT-T10, OPT-T18 |
| OPT-AC-13 | OPT-FR-09 · OPT-QR-01, OPT-QR-08, OPT-QR-09 | OPT-T01, OPT-T18 |
| OPT-AC-14 | OPT-FR-09 · OPT-QR-04, OPT-QR-05, OPT-QR-07, OPT-QR-10 | OPT-T16, OPT-T17, OPT-T18, OPT-T19 |

When authorized work begins, record each slice ID, status, code/artifact revisions, run settings, test results and safe evidence link. Store raw materials in the experiment-owned local directory and link sanitized, versioned evidence from the experiment logbook and evidence index. A technical blocker and a predictive result are separate records. This draft contains planned acceptance checks and evidence requirements. Implementation, data access, fitting and scoring remain unrun.
