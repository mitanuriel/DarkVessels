# CloudSEN12+ bounded sample-access evidence

**12 December 2026 · OPT-CLOUDSEN12-ACCESS-01 · Selective access demonstrated**

The owner accepted the storage evidence and authorized one tightly bounded sample-access probe to inform OPT-T10. The probe obtained one publisher-split training p509 L2A raster and its dense human reference. It made no Copernicus request and ran no encoder or model fitting. No MARIDA data was accessed. The selected acquisition is excluded from all later training, validation and held-out evaluation because its imagery and labels were used for this diagnostic. The [compatibility proposal](opt-2-compatibility-request.md) may use it only as a non-scoring reference.

## Access route and accounting

Pinned publisher repository revision `f9490f7de11b4f387f72ef800e73ccbb754711de` reports CloudSEN12+ v1.1.2. The sampled legacy container's embedded collection record declares dataset version `1.0.1`, TACO version `0.4.0` and CC0-1.0. These are separate version fields. The hash-verified `tacoreader` 0.5.3 source documented the legacy header and Parquet footer layout. It was inspected as source and neither installed nor used for network access. The probe made explicit byte-range GETs and decoded the returned metadata and rasters with local GDAL 3.11.5. [Pinned publisher card](https://huggingface.co/datasets/tacofoundation/cloudsen12/blob/f9490f7de11b4f387f72ef800e73ccbb754711de/README.md) · [Reader release](https://pypi.org/project/tacoreader/0.5.3/)

| L2A shard | Inclusive bytes read | Scope |
| --- | --- | --- |
| `0000` | `0–41`, `19998705932–19999137569` | Header, index and collection documentation only. |
| `0001` | `0–41`, `19999661142–20000525379` | Header and index only. |
| `0005` | `0–41`, `11194591834–11195002898` | Header and index only. |
| `0005` | `782117073–784006149` | Exactly one bounded 1,889,077-byte sample containing `s2l2a.tif`, `target.tif` and their nested metadata. |

Each accepted range returned HTTP 206 with the exact `Content-Range`, stable representation length and validator, and an explicitly bounded read. The reader counted redirects as attempts, validated the requested length against remaining budget before each call, and enforced both a streaming byte cap and the shared monotonic deadline. The reader would reject a 200 response to any range request. The fallback was reviewed through the publisher's link to Science Data Bank. The paper describes its primary GeoTIFF series as L1C, so a version-matched individual L2A object would need separate verification. No GeoTIFF fallback download was needed after the TACO pass. [Publisher GeoTIFF distribution](https://www.scidb.cn/en/detail?dataSetId=2036f4657b094edfbb099053d6024b08&version=V1) · [Dataset paper](https://doi.org/10.1016/j.dib.2024.110852)

| Meter | Observed | Approved probe ceiling |
| --- | ---: | ---: |
| Inbound response body, including three public source/reference files | 3,629,017 bytes (3.46 MiB) | 100 MiB |
| Outbound attempts, including seven redirects | 17 | 20 |
| Elapsed from first reservation through local checks and settlement | 203.335 s | 600 s |
| Peak observed experiment-file footprint, including raw decode scratch and local ledger | 39,649,280 bytes (37.81 MiB) | 256 MiB reserved for this probe within the 5 GB experiment ceiling |
| Maximum separately measured process RSS | 261,750,784 bytes (249.62 MiB) | 4 GiB experiment guard |

The largest RSS was the local verification process. The RSS figure is a per-process observation, and the footprint is a sampled file measurement. The volume showed 33,034,887,168 bytes free at admission and 31,882,006,528 bytes at settlement, above the 25 GiB reserve. The aggregate ledger settled the probe at the measured usage, with one development patch slot and zero Process attempts. Including the prior 60-second offline charge, known experiment usage is 263.335 s, 3,629,017 inbound bytes, 17 attempts and one development patch. Raw imagery, labels, indices and request records remain outside Git in the local `~/Library/Application Support/DarkVessels/ml-optical-quality/cloudsen12-access-01/` directory.

## Sample, labels and model-input checks

| Check | Observation |
| --- | --- |
| Patch and parent identity | `ROI_05715__20191207T100411_20191207T101429_T31NFH`, `high`, p509, publisher training split. The outer `s2_id` is parent **L1C** `S2A_MSIL1C_20191207T100411_N0208_R122_T31NFH_20191207T110231`. Both inner objects and the outer index agree on the footer timestamp `2019-12-07T10:19:00Z`. The timing tokens in the patch name and parent ID are preserved as separate fields. The `s2l2a` member establishes the dataset's L2A raster asset. The exact original Copernicus L2A product, its processing baseline, verified sensing instant and Process scene path remain unbound. |
| Grid and padding | Both TIFFs are 512 × 512 in EPSG:32631, with GDAL affine `[641040, 10, 0, 737040, 0, -10]`. The metadata and TIFF geometry match. Zero-based rows and columns 0–508 are the data footprint. Rows 509–511 and columns 509–511 are zero-filled in all image bands and the label, totaling 3,063 pixels. This sample has **right and bottom** padding, while the card describes left and bottom. Do not treat padded zeros as clear or assume the side for another patch. The declared nodata values are 65,535 and 255 respectively. Neither occurs inside the verified footprint. |
| Human labels | Inside the footprint, 53,564 clear, 96,719 thick cloud, 52,281 thin cloud and 56,517 shadow pixels. All 259,081 reference pixels use the published dense class vocabulary. The proposed non-scoring 256 × 256 crop contains all four classes. |
| Band order | The two TIFFs contain 14 unnamed UInt16 bands and one named Byte target band respectively. The release-specific L2A table supplies the names for the 14-band TIFF: B01, B02, B03, B04, B05, B06, B07, B08, B8A, B09, B11, B12, AOT, WVP. The generic collection table includes B10 and does not describe this L2A member. Use the published L2A table and the pinned Nano order. One-based model reordering is `[2, 3, 4, 8, 5, 6, 7, 9, 11, 12, 1, 10]`. AOT and WVP are outside the model input. |
| Reflectance and normalization | The L2A table supplies the spectral scale 0.0001. The actual TIFF has no embedded per-band scale/offset. B02 at row 128, column 128 is DN 480, corresponding to reflectance 0.048. Applying the v0.1.5 DN-scale `NormalizerV1_2` statistics and default formula yields 0.4046708051. Across all valid spectral pixels, DN → reflectance → DN-equivalent normalization differed from direct DN-scale normalization by at most 8.9 × 10⁻¹⁶ in float64. This is an offline arithmetic check using the tagged package source and statistics. The later check still needs the provider's source identity, actual reflectance/sign and harmonization behavior, masking and real encoder output. |

[Publisher L2A schema and scale](https://huggingface.co/datasets/tacofoundation/cloudsen12/blob/f9490f7de11b4f387f72ef800e73ccbb754711de/README.md) · [Ai2 v0.1.5 normalizer source](https://github.com/allenai/olmoearth_pretrain_minimal/blob/0788576670793a0a43c15f7e608b1afb60750f10/olmoearth_pretrain_minimal/olmoearth_pretrain_v1/data/normalize.py)

| Artifact | SHA-256 |
| --- | --- |
| Selected row JSON | `899c8eb0c7dda13704f1efe3e4c8671c84d29eab71d825ebbdc7abaf47a7d5b6` |
| Selected sample container | `8fb245993fa705081012b0d42e59a4a3a5ee8c734f9737df194fb858502e9e66` |
| L2A TIFF | `d82b316772e179a772cc509d557af9b4eec951471a2df2bafeb97d861130894d` |
| Human label TIFF | `06bc3f7902cac51370808e6045cb438ae929a5e2dcc7f0f1ba30b54d9d30574b` |
| Selected shard footer | `d03474a5d4dd8cceddecf458c9328cc34771350cf7154a1e5f8e13ef6e0ce4ef` |
| Ai2 normalization statistics | `14f1e230b74f6b6ed1ec79f6ab94d62260e559e3c8676db3a44d2779e44fad85` |

## Development cohort feasibility

The route is technically plausible for the required cohort. The two useful indices list 1,743 high p509 training rows and 535 high p509 validation rows. Using metadata only, a conservative screen found 313 training and 93 validation candidates with all four published class percentages at least 1%, excluding the probe's pass and related ROI. A 12-training/8-validation candidate set used distinct spacecraft/date/relative-orbit keys, distinct ROI and equal-area cell keys, and centroid separation over 20 km across all selected samples. Its indexed sample bodies total **35,593,721 bytes**. The largest 32 candidate bodies sum to **67,174,794 bytes**. With the observed one redirect per sample GET, 20 sample reads would take 40 attempts, plus any required metadata or provider comparator calls under the approved aggregate limits.

These checks bound the acquisition route and show candidate diversity without fetching a second sample. The cohort has not passed the approved per-class valid-pixel or independence audit. Rounded area percentages and provisional acquisition keys are screening inputs. Exact pass identities, source masks, overlap checks and matched SCL/CLD validation coverage still need verification under their existing approvals. The sample's local pass key is `S2A / 2019-12-07 / R122`. Carry that key, the parent product, patch and ROI into the exclusion manifest. Exclude its verified aliases and related ROIs under the frozen grouping rules.
