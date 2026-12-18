# 002 — Live Sentinel-1 previews after simulated checkout

Created: 2026-12-18

Status: Feature specification for review. The owner approved the user journey. Implementation and acceptance evidence are pending.

A Buyer or Maritime Analyst who confirms a live Sentinel-1 offer should see progress and receive a viewable, downloadable image for the selected place and observation time. The purchase remains simulated. A successful confirmation acknowledges the order. The preview becomes available only after successful acquisition and validation.

## Changes to the active baseline

These amendments target the [product specification](../../active/specs.md) v1.3. Preserve its identifiers and unrelated criteria. The baseline continues to describe the existing workflow until this change is incorporated.

| Story and criterion | Proposed behaviour |
| --- | --- |
| US-01 AC2, US-15 AC8 | Show the configured maximum area in km² before submission and in the oversized-area error. With the current 25 km² setting, explain “Your selected area exceeds 25 km². Zoom in and draw a smaller area.” Preserve the dates and collection for correction. |
| US-12 AC1–4, US-11 AC2 | Label the source before confirmation. In live mode show the selected Sentinel-1 scene, acquisition time, AOI, dates, simulated quote and expected PNG preview. Explain that no money changes hands. Keep the existing fixture notice for demo purchases. No eligible offer means no checkout. |
| US-11 AC3, AC6 | Replace the post-confirmation redirect to the orders index with the protected detail page of the one order just confirmed. Repeated confirmation returns that same order. Keep My orders as a way to return later. |
| US-04 AC1–5 | Fulfil the confirmed live order using the stored AOI, date interval, collection and selected scene. Verify provenance and usable pixels before publishing the preview. Never substitute demo imagery, a different scene or an old experiment image. |
| US-05 AC1–3 | Display the latest persisted progress automatically while the order is active. Permit manual refresh and reopening. Explain each terminal outcome, stop automatic refresh and give a next action. |
| US-07 AC1–3 | Show the validated image alongside the selected area with acquisition time in UTC, source, dimensions and file size. Offer **View full preview** and **Download PNG**. Clearly identify radar imagery and explain that no vessel detection was performed. |
| US-00, US-15 AC4–7 | Apply the same access checks to order status, inline preview, full preview and download. Buyers see their own records and Maritime Analysts see their organisation’s records. Platform operators have no customer image access. |

### Functional requirements for incorporation

- **FR-02** shall display the configured area limit and reject an over-limit selection before catalogue access, order creation or queueing.
- **FR-03 and FR-20** shall distinguish simulated payment from the imagery source and open the one confirmed order for tracking.
- **FR-06, FR-07 and FR-08** shall bind live acquisition to the confirmed offer and persisted selection, then record verified source and preview metadata.
- **FR-09** shall update active order progress in place and display the terminal result or an actionable explanation without requiring a second purchase.
- **FR-10** shall label demo data separately from Copernicus imagery, including when a demo produces no image.
- **FR-21** shall display the validated rendered PNG on successful live fulfilment and provide user-initiated viewing and downloading of the same stored bytes under FR-18. Confirmation shall never automatically download a file. Viewing or downloading shall never repeat acquisition.
- **FR-18, FR-19, FR-22, FR-25 and FR-26** retain their existing ownership, map, offer and accessibility rules throughout this journey.

Amend the 13 November scope note prospectively to permit controlled customer live-order wiring for Sentinel-1. Retain the exclusions for native satellite products, bulk downloads, Sentinel-2 live acquisition, real payments, browser-controlled provider settings and scientific detection. “Full preview” means the entire rendered image at its available pixel dimensions. Progress updates describe the job as it runs. The imagery describes its recorded observation time.

## Acceptance examples

Use controlled responses and a deterministic clock in automated tests. The [existing scenarios](../../verification/acceptance-catalogue.md) remain applicable except for the explicit checkout destination change. These examples specify expected outcomes, with no passing implementation claimed.

| Scenario | Given and action | Observable result |
| --- | --- | --- |
| AT-CHK-04 · FR-02/03/20/22 | Use the Aarhus example below. Review a trusted live offer and confirm twice. | The offer identifies real imagery and simulated payment. One order and one investigation exist. Both responses lead to the same protected order. My orders can reopen it. Update AT-CHK-02 to match. |
| AT-LIFE-04 · FR-09/25/26 | Keep the order open while its worker advances. Interrupt status retrieval, reconnect, then complete. | Show the latest recorded stage without fabricated percentages. Explain interrupted updates, allow manual refresh and preserve keyboard focus. Completion shows the result and ends refresh. With scripts disabled, a normal reload works. |
| AT-LIVE-06 · FR-06..08/19/21 | Return a matching Sentinel-1 scene with a valid 256 × 256 PNG for the confirmed area. | The open order shows the correct image, AOI, observation time, source, dimensions and byte count. A mismatched identifier or time fails safely. Zero valid pixels yields no usable image. |
| AT-RES-03 · FR-18/21 | An authorised user opens the full preview, downloads it twice and reopens the order. | The inline, full and downloaded PNG bytes match. Only Download PNG requests a file save. No additional provider request, job or order occurs. |
| AT-RES-04 · FR-15/18 | Request each status and image URL directly as an anonymous visitor, another Buyer, a different organisation’s Analyst or an operator. Also test the owning Buyer and same-organisation Analyst. | Only the two authorised roles receive content. Denials disclose no record details, storage paths, credentials or provider references. |
| AT-RES-05 · FR-04/09/10/21 | Exercise generated fixture NoData, live no-data, provider failure, cancellation where supported, and missing stored PNG separately. | Explain the actual cause and next step below. Show no broken image or unusable download. Refresh never starts a replacement acquisition. |
| AT-CHK-05 · FR-02/05/10 | Set the area limit to 25 km² and test just below, exactly at and just above it with otherwise eligible inputs. Repeat with a different configured limit. | Accept up to and including the configured limit. Above it show the current maximum and correction guidance. No provider work on rejection. Fixtures remain offline. |

### What the customer sees when there is no image

- **Generated demo order** — “This simulated order has no image. Load a demo request to see a sample preview.” It makes no claim about Copernicus coverage.
- **No usable live data** — “No usable imagery was available for this area and time. Try another date range or area.”
- **Acquisition failed** — Show a safe reason and whether to try later or contact support. Never describe a provider outage as missing coverage.
- **Cancelled** — Explain that processing stopped and link back to My orders.
- **Stored preview unavailable** — Preserve the original outcome and provenance. Explain that the file is unavailable and provide a support route.

### Aarhus acceptance input

Use Sentinel-1 from 2024-09-09 through 2024-10-09 inclusive. Paste this GeoJSON into Alternative area input. The WGS84 polygon is approximately 24.99999 km². The earlier reference scene was acquired on 2024-10-08 at 17:09:53 UTC. A future live search may offer a different scene. Validate against the offer actually confirmed.

```json
{"type":"Polygon","coordinates":[[[10.194777414112,56.12554716659],[10.275222585887999,56.12554716659],[10.275222585887999,56.17045283341],[10.194777414112,56.17045283341],[10.194777414112,56.12554716659]]]}
```

See the [technical plan](plan.md) and [test-first tasks](tasks.md).
