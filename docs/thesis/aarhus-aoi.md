# Sentinel-1 preview size and coverage at Aarhus Harbour

On 18 December 2026, one Sentinel-1 GRD scene returned complete preview coverage for all five tested areas of interest (AOIs). The largest footprint approached the prototype’s 25 km² cap. Neither acquisition time nor PNG size rose consistently with area.

## Method

The experiment used the Copernicus adapter at baseline `9f0dd4d` (experiment revision `79e1579`, US-04, FR-08, AT-LIVE-01/02). It bypassed Web and PostGIS. A single catalogue search covered the largest rectangle from 9 September through 9 October 2024. The runner requested five sequential 256 × 256 previews and checked the product identifier and UTC timestamp against the selected offer.

All rectangles were centred on 10.235° E, 56.148° N (WGS84). Add and subtract each half-span from the centre to reconstruct the corners. The original calculation used PROJ geodesic distance and polygon area with 1 mm removed from each target side length to avoid rounding over the cap. The largest rectangle measured 24,999,990 m².

| Nominal area (km²) | Longitude half-span (°) | Latitude half-span (°) |
| ---: | ---: | ---: |
| 1 | 0.008044510305 | 0.004490562462 |
| 4 | 0.016089028763 | 0.008981129571 |
| 9 | 0.024133547440 | 0.013471696994 |
| 16 | 0.032178066445 | 0.017962264888 |
| 25 | 0.040222585888 | 0.022452833410 |

## Recorded measurements and limitations

Catalogue lookup including authentication took 857 ms, with a 650-byte search body. All five previews matched one product acquired 8 October 2024 at 17:09:53 UTC. Each contained 65,536 nontransparent pixels out of 65,536, based on the RGBA alpha channel derived from dataMask. Order of acquisition was 9, 1, 25, 4, 16 km².

| Nominal km² | Process JSON bytes | Stored PNG bytes | AcquireAsync ms | Output m/pixel |
|---:|---:|---:|---:|---:|
| 1 | 1894 | 26874 | 332 | 3.91 |
| 4 | 1897 | 64143 | 952 | 7.81 |
| 9 | 1887 | 71492 | 537 | 11.72 |
| 16 | 1909 | 57604 | 423 | 15.63 |
| 25 | 1887 | 62784 | 536 | 19.53 |

AcquireAsync includes provider processing, transfer, validation and local storage. Stored PNG size excludes the archive and reflects canonical re-encoding. The 9 km² PNG exceeded 64 KiB with a valid sub-2 KiB request. All five remained below the separate 2 MiB preview cap. Timing and PNG size did not increase consistently with area.

In Chrome the diagonal quay and adjacent water remain consistent across scales. At 1 km² bright saturated patches and limited context hinder interpretation. At 16–25 km² the broader harbour layout is easier to distinguish. This supports feasibility at the prototype cap for this one scene. No independent control points, repeat timing, detection assessment, other sites or above-cap AOIs were tested. Output pixel spacing does not establish sensor resolution.

Contains modified Copernicus Sentinel data (2024).
