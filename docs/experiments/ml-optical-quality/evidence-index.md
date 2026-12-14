# DarkVessels — Optical Experiment Evidence Index

## 12 December 2026 · OPT-1 closeout and offline OPT-2 evidence

The owner approved the four v0.1 SDD documents and the specified OPT-1 decisions. The [approval record](logbook.md#opt-1-closeout) and approval-status commit `6fe046a` precede the offline implementation. See [task acceptance and traceability](tasks.md#4-traceability-to-the-approved-specification).

| Slice | Result and evidence | Commit |
| --- | --- | --- |
| OPT-T01 | Pass. Recorded approval, reviewed the scoped diff and pinned the planning baseline. | `87fc1a3`, `6fe046a` |
| OPT-T02 | Four offline guard checks pass. Persistent reservations account for failed attempts and partial transfers. The [storage rerun](logbook.md#storage-preflight-rerun--12-december-2026) passed. Real acquisition preflight remains **blocked** by unconfirmed bounded asset routes and open artifact checks. | `78637e0` |
| OPT-T03 | Four checks pass for exact acquisition and grid matching, missing provenance, invalid and ambiguous labels, and independently confirmed water. | `bcbfce9` |
| OPT-T04 | Three checks pass for known reflectance/normalization values, padding, categorical mapping and invalid-input refusal. | `ee1c924` |
| OPT-T05 | Three checks pass for spatial fixture projection, finite four-class output, and a frozen encoder boundary. The Nano contract remains unverified on real weights and rasters. | `83436d7` |
| OPT-T06 | Three checks pass for aligned local statuses, mixed coverage, safe reasons and unavailability. CLD has no shadow output. | `812203a` |
| OPT-T07 | Five checks pass for split leakage, unique pixels, aliases and independent class/group counts. The passing cohort is synthetic. | `3cbb2f1`, `192f18e` |
| OPT-T08 | Five checks pass for SCL/CLD mapping, inclusive thresholds, exact group weighting, both tie-breaks and validation-only selection. No experiment threshold was selected. | `c23ad96` |
| OPT-T09 | Six checks pass for paired metrics, comparator selection, confusion counts, retention, insufficient evidence, unavailable positives and gain/false-flag rules. All inputs are synthetic. | `e77ec24`, `192f18e` |
| OPT-T10 | Not run. Acquisition remains blocked. See the [updated compatibility request](opt-2-compatibility-request.md) and latest follow-up below. | — |

Each introduced software slice ran its tests first and failed at the missing boundary, then passed its focused suite and the cumulative suite. The regrouping regression produced two assertion failures against the initial code before the fix. The final discovery run passed **33/33** in **0.056 s** of test-runner time on arm64 CPython 3.13.11. The process took 0.17 s elapsed with a maximum RSS of 24,051,712 bytes. These measurements describe the offline fixture suite.

```sh
python3.13 -B -m unittest discover -s experiments/ml-optical-quality -v
git diff --name-status d8d9009..HEAD
```

The 33 tests also passed with socket and subprocess audit hooks set to fail any attempted calls. The request JSON and Evalscript passed a separate offline syntax and stubbed single-source check. Tests used local synthetic tuples, stubs and temporary ledgers. Fixture files are versioned with the tests. The RFI test conventions, per-run cap values, narrow request design and fail-closed provenance pattern were reused. The optical validators and scoring use the optical contracts. No RFI file or core application file changed. Core regression execution remains OPT-T18. No real-data, credential, checkpoint or live-provider check was run.

## 12 December 2026 · Read-only preflight follow-up

| Check | Result |
| --- | --- |
| Storage on intended artifact volume | **Pass.** `/System/Volumes/Data` had 31.43 GiB available. Reserving the full 5 GB decimal additional peak leaves 26.77 GiB, or 1.77 GiB above the 25 GiB floor. [Storage observation and arithmetic](logbook.md#storage-preflight-rerun--12-december-2026) |
| Dataset access and support | **Blocked.** Pinned the candidate CloudSEN12+ publisher revision and documented candidate bounded routes. Actual bounded transfers, development support and independent MARIDA eligibility remain unverified. |
| Licensing and model input | **Partial.** Matched the pinned Nano config and license hashes, verified model band order, and documented the required reflectance-to-model-scale check. Selected-asset terms, numerical compatibility and pinned reference bindings remain open. [Public metadata and remaining checks](logbook.md#remaining-blocker-review--12-december-2026) |
| OPT-T10 and later approvals | **Pending.** No provider request, dataset download or model fitting occurred. The operational limits and all subsequent approval gates remain unchanged. |

## 12 December 2026 · Authorized sample-access probe

| Check | Result |
| --- | --- |
| Selective CloudSEN12+ access | **Pass for one sample.** Exact HTTP 206 ranges returned one high p509 L2A sample and its annotations. 3,629,017 bytes, 17 attempts and 203.335 s settled in the aggregate ledger. [Range and resource record](cloudsen12-sample-access.md#access-route-and-accounting) |
| Sample quality and pre-fit cohort feasibility | **Partial.** Matched the sample and label grids, measured right/bottom padding, and checked band order and DN-scale normalization. Metadata supports a plausible 12/8 candidate cohort. Exact class and group eligibility and matched provider validation coverage remain open. The diagnostic acquisition is excluded from all splits. [Sample and cohort evidence](cloudsen12-sample-access.md) |
| OPT-T10 | **Blocked and unrun.** The [updated request](opt-2-compatibility-request.md) now includes the reference crop and landmarks. Exact original L2A identity, time, scene key and explicit owner approval remain pending. |

## 12 December 2026 · Metadata-only Copernicus product discovery

| Check | Result |
| --- | --- |
| Exact L2A product and footprint | **Pass.** Unique online N0500 match, same datatake, T31NFH and both orbits confirmed, full crop within the product footprint. **5 requests, 9,685 bytes, 86.465 s** charged to the aggregate budget. [Discovery evidence](copernicus-product-discovery.md) |
| Exact filtering, rights and inputs | **Specified for review.** Strict `sentinel2ProductId` in the Evalscript with no source substitution. Selected-asset terms and proposed Nano input contract are documented. N0500 versus reference pixel registration and reflectance are still unmeasured. |
| OPT-T10 | **Awaiting approval and unrun.** [Bound request](opt-2-compatibility-request.md) and [exact Process JSON](opt-2-process-request.json) are submitted. No Process call or imagery acquisition was made. All subsequent gates remain unchanged. |

## 12 December 2026 · OPT-T10 execution preflight

| Check | Result |
| --- | --- |
| Owner approval | **Recorded.** The bound protocol and its numerical tolerances were approved for a single OPT-T10 run. [Approval and preflight evidence](logbook.md#opt-t10-execution-preflight--12-december-2026) |
| Storage | **Blocked.** The intended volume had 22.17 GiB free, 2.83 GiB below the 25 GiB reserve before any additional allocation. The 5 GB peak cap stays in force. |
| Request and local artifacts | **Pass offline.** Exact Process JSON and diagnostic reference hashes verified. Existing pinned Nano weights, configuration, license and 34 cached wheels verified. Installed runtime versions match the lock and `pip check` passed. No new artifacts were acquired. |
| Quota and OPT-T10 | **Not run.** No authentication, Catalog or Process call followed the failed storage guard. No reflectance, registration, token, spatial inference or repeatability result is available. |

## 12 December 2026 · OPT-T10 storage and quota recheck

| Check | Result |
| --- | --- |
| Storage on intended volume | **Pass.** The run guard found 30.10 GiB free and 28.71 GiB projected after the 1.5 GB reservation. Projected experiment storage was 4.68 GB. Both approved storage limits held. |
| Account quota | **Blocked at the local parser.** Token and account-only usage returned HTTP 200. The response used strings for the balances and the parser dropped them. The corrected parser passed offline fixtures. |
| Catalog, Process and measurements | **Not run.** Two accounted preflight requests used 2,410 bytes in 0.596 s. No Catalog or Process call followed, and no retry was attempted. [Recheck and ledger evidence](logbook.md#opt-t10-storage-and-quota-recheck--12-december-2026) |

## 14 December 2026 · External storage and fresh OPT-T10 attempt

| Check | Result |
| --- | --- |
| External storage identity and write access | **Pass.** The USB ExFAT volume `/Volumes/Backup Plus` matched the configured UUID. A guarded write, fsync and read-back passed. Runtime, credentials and ledger remain internal. [Storage decision and checks](logbook.md#external-storage-adaptation--14-december-2026) |
| Copy and resource guards | **Pass.** All 40 files matched their originals by SHA-256, with originals retained. Combined observed storage at migration was 3.25 GB, including the copies. All 40 offline tests passed. |
| Fresh attempt preflight and Catalog | **Pass.** Both storage limits and both provider quota meters passed. The pinned request was unchanged and Catalog identified the exact SAFE product and full crop. |
| Process and OPT-AC-10 | **Blocked.** One Process response matched the expected raster grid and bands, but returned no tile provenance and 0/65,536 valid pixels. No numerical comparison, registration or encoder measurements were produced. The fresh attempt used 11,242 inbound bytes and 2.813 s in the live sequence, with no retry. [L2A attempt evidence](logbook.md#opt-t10-fresh-attempt--14-december-2026) |
