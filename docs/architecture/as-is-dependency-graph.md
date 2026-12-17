# DarkVessels: As-is dependency graph

**Snapshot:** integrated `develop` at `99664cc26651c166503651015db831e6e9be34e2`. This is a source snapshot, not a deployment claim. The isolated optical experiment is not included.

## Direct .NET project references

Arrows point from the referencing project to the referenced project. Each arrow is one direct MSBuild `ProjectReference`; transitive references, NuGet packages, and browser assets are not shown. Project names omit `DarkVessels.` All eight projects target `net10.0`.

```mermaid
flowchart LR
    subgraph APP["Application projects"]
        WEB["Web"]
        WORKER["Worker"]
        MIGRATOR["Migrator"]
        INFRA["Infrastructure"]
        DOMAIN["Domain"]
    end
    subgraph TESTS["Test projects"]
        UNIT["Domain.Tests"]
        INFRA_TESTS["Infrastructure.IntegrationTests"]
        WEB_TESTS["Web.IntegrationTests"]
    end
    WEB --> DOMAIN
    WEB --> INFRA
    WORKER --> DOMAIN
    WORKER --> INFRA
    MIGRATOR --> INFRA
    INFRA --> DOMAIN
    UNIT --> DOMAIN
    INFRA_TESTS --> DOMAIN
    INFRA_TESTS --> INFRA
    INFRA_TESTS --> MIGRATOR
    INFRA_TESTS --> WORKER
    WEB_TESTS --> INFRA
    WEB_TESTS --> WEB
```

`Domain` has no project or package reference. Infrastructure supplies persistence and adapter implementations; it introduces EF Core and Npgsql/PostGIS dependencies. The Web host adds ASP.NET Core Identity and supports a SQLite Identity configuration outside the depicted Compose profile. JavaScript client checks run through `npm run test:client` and are not a .NET project. Real PostGIS integration and migration tests have a separate, disposable `compose.test.yml` profile.

## Compose fixture runtime

Arrows depict calls, database access, or mounted storage, not project references. The dashed browser tile request is an external map dependency, not a satellite acquisition call.

```mermaid
flowchart LR
    BROWSER["Browser / Leaflet"]
    TILES["OpenStreetMap tile service"]
    subgraph STACK["Local fixture Compose stack"]
        WEB["Web / Razor Pages"]
        WORKER["Worker / fixture investigations"]
        MIGRATOR["Migrator / maintenance profile"]
        DB["PostgreSQL / PostGIS"]
        DBVOL[("postgis-data volume")]
        KEYS[("web-data-protection volume")]
    end
    BROWSER -->|"HTTP via loopback port 5055 by default"| WEB
    BROWSER -.->|"Browser-side basemap tiles"| TILES
    WEB -->|"Identity + operational data; readiness probe and heartbeat read"| DB
    WORKER -->|"Polls and updates investigations; writes heartbeat"| DB
    MIGRATOR -->|"Explicit one-shot operational schema migration"| DB
    DB -->|"Persistent database files"| DBVOL
    WEB -->|"Persistent Data Protection keys"| KEYS
```

Web and Worker communicate indirectly through the operational database, not through a Web-to-Worker HTTP endpoint or a message broker. The Identity and operational databases share the PostGIS service in this Compose profile, on an internal data network with no host database port. Fixture offers/outcomes/previews use embedded data in this configuration. The source contains Copernicus adapter code, but this snapshot's default Web and Worker wiring is fixture-only: no active Copernicus dependency is drawn. Compose egress availability does not imply live acquisition.

## Source and verification

- Project membership: [`DarkVessels.sln`](../../DarkVessels.sln). Direct edges: the eight `.csproj` files under [`src/`](../../src/) and [`tests/`](../../tests/).
- Runtime: [`compose.yml`](../../compose.yml), [`Dockerfile`](../../Dockerfile), [Web startup](../../src/DarkVessels.Web/Program.cs), [Worker composition](../../src/DarkVessels.Worker/WorkerComposition.cs), [Migrator](../../src/DarkVessels.Migrator/Program.cs), and the [container topology](containerized-runtime.md).
- Browser and test tooling: [home map](../../src/DarkVessels.Web/wwwroot/js/home-map.js), [`package.json`](../../package.json), and [`compose.test.yml`](../../compose.test.yml).
- Static verification at the pinned revision: all eight project files were parsed as XML, all 13 direct references matched the diagram, and the graph is acyclic. The runtime view was cross-checked against source and Compose configuration; no containers were started, no Mermaid rendering was run, and no external provider was contacted during verification.
