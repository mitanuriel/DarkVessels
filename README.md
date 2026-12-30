# DarkVessels

DarkVessels is a .NET 10 prototype for ordering satellite imagery of a maritime area. Draw a polygon or rectangle on a map, choose a date range and review the available scenes. After you confirm an order, a background worker prepares the result. You can return to it later under **My orders**.

The local demo uses [fixtures](fixtures/v1) with sample offers for Sentinel-1 radar and Sentinel-2 optical imagery. You can try it without a Copernicus account. Payments and vessel markers are simulated.

## Run the demo locally

You’ll need Docker with Compose v2.

From the repository root, copy [`.env.example`](.env.example) to `.env`. The example values are sufficient for a local demonstration. Use your own passwords for any persistent or shared environment.

```sh
docker compose --profile maintenance build postgis web worker migrator
docker compose up -d --wait postgis
docker compose --profile maintenance run --rm migrator
docker compose up -d web worker
```

Open [http://127.0.0.1:5055](http://127.0.0.1:5055) once Web and Worker have started. If you changed `DARKVESSELS_WEB_PORT`, use that port instead.

## Try a sample order

1. Choose **Create a demo account**. If you already have an account, sign in and start a new data request.
2. Select **Load a demo request** to fill in a known Sentinel-1 example. Other areas or dates may have no matching sample.
3. Choose **Purchase data**, review the selection and select **Continue to purchase**. **Confirm purchase** creates the order.
4. Follow the status on the order page. When processing succeeds, choose **Review result and selected area** to see the preview.

The local configuration limits requests to **25 km²** and **31 days**, including both dates. You can also enter a GeoJSON Polygon instead of drawing on the map.

## Stop the demo

Use `docker compose down` to stop the stack. Adding `-v` deletes the volumes holding local accounts, orders and Data Protection keys.
