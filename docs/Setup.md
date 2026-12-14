# Setup

This file explains how to setup the app and what external services you need to configure.

## Geoapify configuration

> Geoapify is used to retrieve locations around you when adding a location to a beer log.

Create a key at [Geoapify](https://myprojects.geoapify.com/) and configure
`Geoapify:ApiKey` on the API server, for example with the environment variable
`Geoapify__ApiKey`. Pass that variable to the container as well when using Docker.
Keep the actual key out of source control and frontend `VITE_*` variables.

All provider requests run through the backend; the browser never receives the
key. The HTTP client suppresses URL logging because provider URLs include the
key and location. Device coordinates are sent to Geoapify only after the user
requests nearby suggestions. Browser geolocation requires HTTPS or localhost.

- `GET /api/location/nearby?latitude=48.13715&longitude=11.57612` returns an array
  of `{ id, name, address, latitude, longitude, distance }` suggestions; distance
  is in meters when available.

Invalid inputs return 400. An unconfigured key returns 503, provider failures
return 502, and provider timeouts return 504, without forwarding provider errors.
Coordinates/manual names remain usable when suggestions are unavailable. The frontend
caches queries in memory for five minutes and requests nearby places after the user
chooses to use their current location.
No schema migration is needed: selected names and coordinates use the existing
beer-log location fields. Provider IDs are used for suggestions, not persisted.

Bruno includes a request for the nearby-location endpoint. Verify nearby results
with a configured key, plus invalid coordinates and the missing-key fallback.

## Photo storage and maintenance

Photos and their original/thumbnail/display variants remain in SQL Server, covered
by the same database backup and restore as beers and logs. No object-storage service
or additional photo volume is required. Keep the existing persistent SQL data
volume; container writable layers alone are not durable storage.

Magick.NET ships its native image processing binaries with the API. No separate
ImageMagick process or scheduler container is needed. The API container must have
a writable temporary directory for bounded native image-processing scratch space.
Keep Magick.NET updated and verify HEIC/HEIF and AVIF decoding when changing runtime
images or target architectures. Application-level upload and processing limits
are described in [Design](Design.md).

Migrations apply automatically at startup. Back up the database before upgrading.
The photo migration retains legacy images during background conversion, temporarily
duplicating those originals in the database; budget for the additional data and
transaction-log space. Normal usage also stores an original plus two compressed
derivatives per photo. Reconsider file/object storage if backup size or measured
database growth becomes a problem; multiple sizes alone do not require it.

Watch API logs for legacy conversion warnings and daily cleanup completion/failure.
Cleanup runs at 03:00 UTC, catches up after downtime, and retries failures after
five minutes. Legacy conversion retries invalid images daily; replacing an invalid
photo through the UI is another recovery option. Neither worker deletes attached
originals. The app does not add authentication for photo URLs: opaque IDs are not
access control, so keep deployment behind the same access restrictions as the API.