# Controlled Copernicus live catalogue check

**Status:** Explicit local-only `DEV-09D` check passed on 13 November 2026\
**Scope:** OAuth client-credentials exchange and one bounded Sentinel-1 GRD catalogue search\
**Excluded:** Preview imagery, Process API, customer-order wiring, background fulfilment, deployment, and normal CI

The check uses the Worker project's .NET User Secrets store because the future acquisition boundary belongs to the server-side worker. Credential values must never be committed, pasted into documentation, placed in a command line, or sent to browser code.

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

## Run only the explicit live category

Build and run the named check deliberately:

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
```

The request is fixed to:

- collection `sentinel-1-grd`;
- polygon `10.0000,56.0000` to `10.0100,56.0100`;
- 9 September through the inclusive end of 9 October 2024;
- one returned offer at most; and
- a 20-second total OAuth-plus-catalogue timeout.

The client disables automatic redirects. It prints only whether one sanitised offer returned and the elapsed milliseconds; it does not print the client identifier, secret, token, source identifier, or raw response.

## Recorded bounded result

The authorised `Category=LiveCopernicus` run passed `1` test with `0` failures. CDSE accepted the OAuth client-credentials exchange and returned exactly one sanitised Sentinel-1 offer for the fixed AOI/date request. The check reported `823 ms`; the complete test command took `1.3023 s`.

The credential values existed only in the local Worker User Secrets store. Neither value, the bearer token, the provider source identifier, nor the raw response was printed or copied into repository evidence. This result proves the bounded catalogue handshake only. It is not evidence of preview imagery, Process API execution, an application order, background fulfilment, Web/Worker registration, or persisted provenance.

## Remove the injected copy when no longer needed

The owner-managed original should remain in its secure storage. Remove only the .NET User Secrets copy with:

```zsh
dotnet user-secrets remove --project src/DarkVessels.Worker "Copernicus:ClientId"
dotnet user-secrets remove --project src/DarkVessels.Worker "Copernicus:ClientSecret"
```

Official protocol references: [CDSE authentication](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Overview/Authentication.html), [Catalog API](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Catalog.html), and [Sentinel-1 GRD](https://documentation.dataspace.copernicus.eu/APIs/SentinelHub/Data/S1GRD.html).
