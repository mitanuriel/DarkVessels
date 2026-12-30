# DarkVessels

DarkVessels is a .NET 10 prototype for ordering satellite imagery of a maritime area. Draw a polygon or rectangle on a map, choose a date range and review the available scenes. After you confirm an order, a background worker prepares the result. You can return to it later under **My orders**.

This Datamatiker final project explores how to test and deploy a containerised application. It independently recreates part of a maritime data workflow without using proprietary code or data. **All payments are simulated.** DarkVessels does not detect vessels or match imagery to AIS records.

## Satellite imagery and demo data

| Mode | Where it runs | What you get |
| --- | --- | --- |
| **Fixture** | Default Docker Compose setup, CI and the private Hetzner deployment | Repeatable offers from [sample data](fixtures/v1). The demo request includes a sample preview and simulated markers. No Copernicus account is needed. |
| **Live Copernicus** | Explicitly enabled in local runs | A catalogue of existing scenes. A successful order returns a downloadable **256 × 256 PNG** of the selected area. The full satellite product stays with Copernicus. |

Web and Worker use the data source configured on the server. In live mode you choose one collection per search.

- **Sentinel-1 GRD** is the default. Radar works through cloud and at night. Brightness in the greyscale preview represents radar backscatter.
- **Sentinel-2 L2A** is opt-in. The true-colour preview combines the red, green and blue bands. The cloud percentage, when available, describes the whole satellite tile. A harbour inside that tile can be clearer or cloudier.

The [radar trial at Aarhus Harbour](docs/thesis/logbook.md#change-002-live-aarhus-checkout) and [optical trials at Aarhus and Rotterdam](docs/thesis/logbook.md#live-optical-checkout) used real Copernicus imagery. The [Aarhus performance measurements](docs/thesis/aarhus-aoi.md) compare five areas from one radar scene.

## Run the demo locally

From the repository root, use Docker with Compose v2. If you do not already have a `.env` file, copy [`.env.example`](.env.example) to `.env`. Set distinct local values for `DARKVESSELS_DB_PASSWORD` and `DARKVESSELS_FIXTURE_PASSWORD`. Keep `.env` out of version control.

```sh
docker compose --profile maintenance build postgis web worker migrator
docker compose up -d --wait postgis
docker compose --profile maintenance run --rm migrator
docker compose up -d web worker
```

Open [http://127.0.0.1:5055](http://127.0.0.1:5055) once Web and Worker have started. If you changed `DARKVESSELS_WEB_PORT`, use that port instead.

1. Choose **Create a demo account**. If you already have an account, sign in and start a new data request.
2. Select **Load a demo request** to fill in a known Sentinel-1 example. Other areas or dates may have no matching sample.
3. Choose **Purchase data**, review the selection and select **Continue to purchase**. Only **Confirm purchase** creates the order.
4. Follow the status on the order page. When processing succeeds, choose **Review result and selected area** to see the preview.

The local configuration limits requests to **25 km²** and **31 days**, including both dates. You can also enter a GeoJSON Polygon instead of drawing on the map.

If the app is slow to start, check the [health endpoints](specs/contracts/operational-health.openapi.json). `/health/live` checks that Web is running and `/health/ready` checks database connectivity and the worker heartbeat.

Use `docker compose down` to stop the stack. Adding `-v` deletes the volumes holding local accounts, orders and Data Protection keys.

## How an order is processed

The **Web** application uses ASP.NET Core Razor Pages and Leaflet. PostGIS validates the area. On confirmation, Web saves the order and queues the work in a single PostgreSQL transaction. A separate **Worker** picks up the job from PostgreSQL. The one-off **Migrator** applies operational schema changes before Web and Worker start.

In live mode, Web searches the Copernicus Data Space Ecosystem through the Sentinel Hub Catalog API. The worker requests the selected scene through the Process API and saves the PNG outside the web root. An authorised user can explore and download the saved preview without another Copernicus request.

Live checkout requires server-side credentials and private preview storage accessible to Web and Worker. Enable `SourcePolicy:Sentinel2Enabled` in both services to add optical scenes to an existing live setup. See the [live checkout configuration](src/DarkVessels.Infrastructure/Providers/LiveCheckoutComposition.cs) and [provider checks](docs/testing/copernicus-live.md).

## Verification and deployment

The [CI workflow](.github/workflows/ci.yml) runs unit tests and exercises database operations against PostGIS. It also checks the Dockerfile and starts the container stack. A complete browser checkout is still outside CI. The [passive ZAP check](docs/thesis/evidence-index.md#passive-response-coverage) covers five anonymous responses from an isolated fixture application.

Caddy provides private HTTPS for the [Hetzner deployment](docs/thesis/evidence-index.md#private-fixture-deployment). Public DNS and a publicly trusted certificate remain open. Full restoration of a production archive and rollback between releases have not been verified.

> **Before a release**
>
> Merging into `main` or manually starting CI on `main` can publish images to GHCR and automatically upgrade the private VM. Read the [release procedure](docs/deployment/release.md#release-procedure) first. Use a pull request to `develop` for verification without deployment.

## Project documentation

Start with the [repository map](docs/repository-map.md) to find implementation files and focused tests, or the [evidence index](docs/thesis/evidence-index.md) to see what was verified and under which conditions.

<details>
<summary>Specifications, architecture and test documentation</summary>

- **Requirements** · [Specification map](specs/README.md) · [Constitution](specs/constitution.md) · [Product specification](specs/active/specs.md) · [Technical plan](specs/active/plan.md) · [Tasks](specs/active/tasks.md) · [Map interface](specs/active/map-first-web-experience.md)
- **Architecture** · [Dependency graph](docs/architecture/as-is-dependency-graph.md) · [Domain and lifecycle](docs/architecture/minimal-domain-and-lifecycle.md) · [Security and UI flow](docs/architecture/security-ui-operations.md) · [Local container runbook](docs/architecture/containerized-runtime.md#local-fixture-runbook) · [Initial design review](docs/architecture/gate-a-review.md)
- **Data and contracts** · [Fixture contract](specs/verification/fixture-contract.md) · [Sentinel Hub API subset](specs/contracts/copernicus-sentinel-hub.openapi.yaml) · [Optical preview specification](specs/changes/005-sentinel-2-preview/specs.md)
- **Testing** · [Test strategy](docs/testing/test-strategy.md) · [Acceptance scenarios](specs/verification/acceptance-catalogue.md) · [Traceability matrix](docs/testing/traceability.md) · [CI profile](docs/testing/ci-pipeline.md) · [DateRange mutation tests](docs/testing/mutation-testing-feasibility.md)
- **Development** · [Delivery routine](docs/requirements/delivery-routine.md) · [AI-assisted work](AGENTS.md) · [Project logbook](docs/thesis/logbook.md)

</details>
