# 005 — Sentinel-2 true-colour previews

Created: 2026-12-19

Status: Proposed for owner review under TDD-05. The approved v1.4 baseline remains in force. This proposal authorises no live requests.

## Purpose

As a Buyer or Maritime Analyst, I want to choose a natural-colour image of a harbour so I can recognise water, land, quays and nearby infrastructure. I can still choose radar when cloud or darkness makes optical imagery less useful.

## Proposed change to live Copernicus mode

Offer two ways to view the selected area.

- Sentinel-1 GRD — Radar. The existing greyscale preview shows radar backscatter. Radar works day and night and through cloud.
- Sentinel-2 Level-2A — True colour. The preview combines visible red, green and blue bands. It needs daylight. Cloud, haze and shadow can obscure the harbour.

A live search queries the catalogue now. The image shows the scene at its recorded observation time. Neither option performs vessel detection.

## Acceptance criteria

1. Selection · US-01, US-02, US-15

When both collections are enabled, show one labelled choice between Radar and True colour, with Radar selected initially. Explain the difference before search. Switching collection retains the area and dates. It starts no search and places no order. Keep Polygon, Rectangle, Keep square and the keyboard GeoJSON alternative. In live mode, require exactly one enabled collection per search. Fixture mode continues to accept either collection or both.

2. Bounds and availability · US-02, US-04

Keep the current application limits of 25 km², 31 inclusive days, 512 polygon positions including closure and up to five offers per search. Validate on the server. Reject invalid or disabled choices before provider access and retain the other inputs for correction. Never switch collection or source mode silently.

3. Scene discovery · US-12

Search only the requested collection, area and dates. Show the collection, scene identifier, UTC acquisition time and spatial context for every offer. For Sentinel-2, show the reported tile cloud percentage or “Cloud cover unknown”. Explain that the selected area may be clearer or cloudier than the whole tile. Keep the existing offer ordering. Do not hide scenes using a default cloud threshold.

If no eligible scene is found, prevent checkout and suggest changing dates, area or collection. Explain a failed search separately. Never issue a second search automatically to fill an empty result.

4. Purchase review · US-11, US-12

Show the selected scene, sensor, observation time, area, dates, simulated quote and expected image type before confirmation. Repeat the cloud information for an optical offer. An explicit confirmation creates one order and one investigation. Repeating it returns the same order. A stale or mismatched offer cannot create work. No money changes hands.

5. Fulfilment · US-04, US-05

The Worker must use the confirmed collection, scene, observation time and saved footprint. For Sentinel-2, render a clipped true-colour PNG from that observation alone. Do not fill gaps with another date, product, radar image or fixture. Show progress through the existing order page.

A valid response with no covered pixels produces NoData. A cloudy image with valid pixels remains an image and carries the cloud warning. Unverified provenance, inconsistent metadata or an invalid image fails safely without publishing a preview. Provide an actionable explanation without exposing credentials or provider payloads.

6. Saved image and download · US-07, US-15

On both the completed order and result page, show “Sentinel-2 L2A · True colour”, the bounds centre when available, source identifier, acquisition time in UTC, cloud information, image dimensions, file size and Copernicus attribution. Explain that clouds may obscure the view and that no vessel detection was performed. Use optical wording in the title, image description and download filename. Existing Sentinel-1 results keep their radar labels.

Keep the 256 × 256 preview. Zoom to 4×, pan and recenter locally, including after automatic completion. Zoom enlarges saved pixels. It adds no detail. Viewing and downloading use the same validated PNG bytes without another acquisition. Without JavaScript the image and links remain accessible.

7. Privacy and fixture behaviour · US-00, US-03

Buyers can view their own results and Maritime Analysts can view their organisation’s results. Check access on every order, result, image and download request. Deny unrelated users and Platform Operators access to customer images. Fixture mode stays clearly labelled, deterministic and independent of Copernicus credentials or network access.

## Outside this proposal

Combined live searches, automatic cloud removal, multi-date mosaics, higher-resolution products, native data downloads, automatic acquisition retries, real payment and vessel detection remain out of scope.

## Decision requested

Approve Sentinel-2 Level-2A as a second live option, with one collection per search, Radar as the default and tile cloud information shown without an automatic cutoff. Implementation and any quota-consuming verification are separate steps.
