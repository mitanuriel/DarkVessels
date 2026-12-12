# DarkVessels — Optical Experiment Evidence Index

## 12 December 2026 · OPT-1 closeout and offline OPT-2 evidence

The owner approved the four v0.1 SDD documents and the specified OPT-1 decisions. The [approval record](logbook.md#opt-1-closeout) and approval-status commit `6fe046a` precede the offline implementation. See [task acceptance and traceability](tasks.md#4-traceability-to-the-approved-specification).

| Slice | Result and evidence | Commit |
| --- | --- | --- |
| OPT-T01 | Pass. Recorded approval, reviewed the scoped diff and pinned the planning baseline. | `87fc1a3`, `6fe046a` |
| OPT-T02 | Four offline guard checks pass. Persistent reservations account for failed attempts and partial transfers. Real acquisition preflight is **blocked** by volume headroom, unconfirmed bounded asset routes and open artifact checks. | `78637e0` |
| OPT-T03 | Four checks pass for exact acquisition and grid matching, missing provenance, invalid and ambiguous labels, and independently confirmed water. | `bcbfce9` |
| OPT-T04 | Three checks pass for known reflectance/normalization values, padding, categorical mapping and invalid-input refusal. | `ee1c924` |
| OPT-T05 | Three checks pass for spatial fixture projection, finite four-class output, and a frozen encoder boundary. The Nano contract remains unverified on real weights and rasters. | `83436d7` |
| OPT-T06 | Three checks pass for aligned local statuses, mixed coverage, safe reasons and unavailability. CLD has no shadow output. | `812203a` |
| OPT-T07 | Five checks pass for split leakage, unique pixels, aliases and independent class/group counts. The passing cohort is synthetic. | `3cbb2f1`, `192f18e` |
| OPT-T08 | Five checks pass for SCL/CLD mapping, inclusive thresholds, exact group weighting, both tie-breaks and validation-only selection. No experiment threshold was selected. | `c23ad96` |
| OPT-T09 | Six checks pass for paired metrics, comparator selection, confusion counts, retention, insufficient evidence, unavailable positives and gain/false-flag rules. All inputs are synthetic. | `e77ec24`, `192f18e` |
| OPT-T10 | Not run. The [compatibility request](opt-2-compatibility-request.md) is a draft with an unbound sample and product. Acquisition remains blocked. | — |

Each introduced software slice ran its tests first and failed at the missing boundary, then passed its focused suite and the cumulative suite. The regrouping regression produced two assertion failures against the initial code before the fix. The final discovery run passed **33/33** in **0.056 s** of test-runner time on arm64 CPython 3.13.11. The process took 0.17 s elapsed with a maximum RSS of 24,051,712 bytes. These measurements describe the offline fixture suite.

```sh
python3.13 -B -m unittest discover -s experiments/ml-optical-quality -v
git diff --name-status d8d9009..HEAD
```

The 33 tests also passed with socket and subprocess audit hooks set to fail any attempted calls. The request JSON and Evalscript passed a separate offline syntax and stubbed single-source check. Tests used local synthetic tuples, stubs and temporary ledgers. Fixture files are versioned with the tests. The RFI test conventions, per-run cap values, narrow request design and fail-closed provenance pattern were reused. The optical validators and scoring use the optical contracts. No RFI file or core application file changed. Core regression execution remains OPT-T18. No real-data, credential, checkpoint or live-provider check was run.
