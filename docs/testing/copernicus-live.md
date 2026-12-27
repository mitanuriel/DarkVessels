# Controlled Copernicus live catalogue and preview checks

**Status:** Explicit local-only `DEV-09D` catalogue and `DEV-09E` preview checks passed on 13 November 2026\
**Scope:** OAuth client-credentials exchange, one bounded Sentinel-1 GRD IW/DV/HIGH catalogue search, and one fixed 256×256 Process preview stored behind an opaque temporary reference\
**Excluded from these November checks:** Customer-order wiring, result/provenance persistence, background fulfilment registration, customer presentation, deployment, native product download, Sentinel-2, and normal CI

The check uses the Worker project's .NET User Secrets store because the acquisition boundary belongs to the server-side worker. Credential values must never be committed, pasted into documentation, placed in a command line, or sent to browser code.

For subsequent local checkout evidence, see the [radar trial](../thesis/logbook.md#change-002-live-aarhus-checkout) and [optical trial](../thesis/logbook.md#live-optical-checkout). The commands below test only the bounded adapter.

## Store the local values without shell-history exposure

Run these commands yourself from the repository root in `zsh`. The prompts keep the values out of the command text; the secret prompt is masked.

```zsh
read "DV_CDSE_CLIENT_ID?CDSE client ID: "
read -s "DV_CDSE_CLIENT_SECRET?CDSE client secret: "
print
dotnet user-secrets set --project src/DarkVessels.Worker "Copernicus:ClientId" "$DV_CDSE_CLIENT_ID"
dotnet user-secrets set --project src/DarkVessels.Worker "Copernicus:ClientSecret" "$DV_CDSE_CLIENT_SECRET"
unset DV_CDSE_CLIENT_ID DV_CDSE_CLIENT_SECRET
```

Do not use `dotnet user-secrets list` as evidence because it prints the stored values. The live test itself checks that both values exist before it constructs the provider.

## Run only an explicit live category

Build once, then run either named check deliberately. The categories have separate gates so acquiring imagery is never implied by enabling the catalogue check.

```zsh
dotnet build DarkVessels.sln --configuration Release --no-restore --warnaserror

RUN_LIVE_COPERNICUS_TESTS=true \
SourcePolicy__Mode=Live \
SourcePolicy__LiveEnabled=true \
dotnet test tests/DarkVessels.Infrastructure.IntegrationTests/DarkVessels.Infrastructure.IntegrationTests.csproj \
  --configuration Release \
  --no-build \
  --filter 'Category=LiveCopernicus' \
  --logger 'console;verbosity=normal'

RUN_LIVE_COPERNICUS_PREVIEW_TESTS=true \
SourcePolicy__Mode=Live \
SourcePolicy__LiveEnabled=true \
dotnet test tests/DarkVessels.Infrastructure.IntegrationTests/DarkVessels.Infrastructure.IntegrationTests.csproj \
  --configuration Release \
  --no-build \
  --filter 'Category=LiveCopernicusPreview' \
  --logger 'console;verbosity=normal'
```

Both checks start from the same fixed request:

- collection `sentinel-1-grd`, filtered to IW dual-polarisation, high-resolution products;
- polygon `10.0000,56.0000` to `10.0100,56.0100`;
- 9 September through the inclusive end of 9 October 2024;
- one returned offer at most; and
- a 20-second total OAuth-plus-catalogue timeout.

The preview check then takes the one sanitised returned offer and fixes the Process request to its UTC acquisition day, the same trusted polygon, `sentinel-1-grd`, IW/DV, high resolution, most-recent mosaicking, gamma-zero ellipsoid backscatter, orthorectification, Copernicus 30 m DEM, a server-owned VV/data-mask evalscript, 256×256 pixels, and a 2 MiB response ceiling. It requires a two-member `application/x-tar` response containing only `default.png` and projected `userdata.json`; returned product identifier/exact-time metadata must match the selected offer and must report at least one valid rendered pixel before the PNG is canonically re-encoded and stored.

Both clients disable automatic redirects. The catalogue check prints only a sanitised count and elapsed milliseconds. The preview check prints only dimensions, byte count, and elapsed milliseconds. Neither prints the client identifier, secret, token, source identifier, raw response, opaque preview reference, or local path.

## Temporary preview storage

The live preview test creates a unique directory beneath the operating system's temporary root. `FileSystemProviderPreviewStore` validates PNG chunks/CRCs/RGBA scanlines, canonically re-encodes only the decoded image, and publishes it atomically with private permissions under a random name, while the provider outcome contains only a `preview://v1/...` reference. The test reads the preview through that reference, asserts there is no partial temporary member, and deletes the entire temporary root in `finally`. The test then verifies that the directory no longer exists. No downloaded image belongs in the repository or in `data/previews` during this check.

## Recorded bounded result

The authorised `Category=LiveCopernicus` run passed `1` test with `0` failures. CDSE accepted the OAuth client-credentials exchange and returned exactly one sanitised Sentinel-1 IW/DV offer for the fixed AOI/date request. The check reported `823 ms`; the complete test command took `1.3023 s`.

The final separately authorised `Category=LiveCopernicusPreview` run passed `1` test with `0` failures. It repeated the bounded IW/DV/HIGH catalogue selection, CDSE returned the matching Process archive with valid-pixel evidence, and the adapter/store validated, canonically re-encoded, and reread one 256×256 PNG of `28,668` bytes in `1,120 ms`. The temporary store was removed afterward.

The credential values existed only in the local Worker User Secrets store. Neither value, the bearer token, provider source identifier, raw response, opaque preview reference, nor local path was printed or copied into repository evidence. Together these results prove the bounded catalogue handshake and one unregistered rendered-preview/storage path only. They are not evidence of an application order, background fulfilment, Web/Worker registration, persisted live result/provenance, customer presentation, deployment, native product download, or Sentinel-2 support.

## Remove the injected copy when no longer needed

The owner-managed original should remain in its secure storage. Remove only the .NET User Secrets copy with:

```zsh
dotnet user-secrets remove --project src/DarkVessels.Worker "Copernicus:ClientId"
dotnet user-secrets remove --project src/DarkVessels.Worker "Copernicus:ClientSecret"
```

Official protocol references: [CDSE authentication](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Overview/Authentication.html), [Catalog API](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Catalog.html), [Process API reference](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/ApiReference.html), [Sentinel-1 Process examples](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Process/Examples/S1GRD.html), [Process metadata](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/UserGuides/Metadata.html), and [Sentinel-1 GRD](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html).

## Change 005 and the optical option

The earlier Sentinel-1 checks do not exercise Sentinel-2. The [optical profile](../../specs/changes/005-sentinel-2-preview/plan.md) defaults to off. It requires the AddSelectedTileCloud migration and matching `SourcePolicy__Sentinel2Enabled=true` on Web and Worker in an otherwise configured live environment. Leave it off for existing radar installations. Fixture mode uses no provider. See [offline evidence](../thesis/logbook.md#sentinel-2-offline-verification). Enabling real calls requires a separate scope and quota decision.
