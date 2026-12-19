# 005 — Test-first delivery checklist

Baseline develop 9fbd186. Proposal only. See the [specification](specs.md), [plan](plan.md) and [scenarios](../../verification/acceptance-catalogue.md#proposed-sentinel-2-preview-scenarios--change-005).

- [ ] S2-01 · Resolve TDD-05 with the owner. If approved, amend the active source policy, US-01/02/04/07/11/12/15, plan, backlog, fixture notes, map guidance and traceability. Keep historical scope decisions intact. Confirm quote policy and the contract change before implementation.
- [ ] S2-02 · AT-S2-01/02. Specify outbound OpenAPI alternatives first. Write failing offline tests for collection isolation, optical metadata, time boundaries, unknown and invalid cloud percentages, disabled mode, 512/513 closed positions and outgoing byte limits. Prove rejected inputs make zero provider calls.
- [ ] S2-03 · AT-S2-03/04. Start with failing synthetic adapter and connected Buyer → checkout → Worker → result tests. Check duplicate and stale confirmations, contributor identity, RGB channel order, valid black pixels, alpha, empty mask, wrong products and archive limits. Verify no published file or result on failure. Run both PostgreSQL 17/PostGIS suites sequentially.
- [ ] S2-04 · AT-S2-05/06. Test protected HTTP responses and the existing viewer first. Exercise desktop, narrow touch, keyboard, blocked tiles, no scripts, automatic completion and restart with synthetic images. Retain historical radar and dual-collection fixture regression cases.
- [ ] S2-05 · Record actual commands, outcomes, limitations and per-collection evidence. Keep default tests offline. A separate live trial requires explicit owner approval of scope and request budget. No implicit retries.

Documentation review only. No implementation, provider verification or runtime pass claimed.

Documentation checks passed for links, dates, stories, six scenario IDs and `git diff --cached --check`. See the [logbook](../../../docs/thesis/logbook.md) for the comparison baseline.
