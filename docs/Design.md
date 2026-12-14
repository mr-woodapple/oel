# Design

This file includes design decisions and explains how certain components work.

## Beer-log locations

The location picker opens a nested drawer with two options:

- **In der Nähe** asks for browser location permission and suggests up to 20
  nearby places within 1 km. You can also keep just the device coordinates.
- **Manuell** accepts latitude, longitude, and an optional custom name.

Every selection can be renamed before **Ort übernehmen** applies it to the
beer-log form. Cancelling discards the location draft. The log itself is saved
only when the parent form is submitted. Empty coordinates are not treated as
zero; zero is a valid coordinate. Browser location permission is not required
for manual entry. Using the current location fills the coordinates directly;
choosing a nearby suggestion replaces them with that place's coordinates and name.

## Beer origin

Beers can optionally store a country of origin. Choose **Herkunftsland** when
creating or editing a beer; **Keine Angabe** leaves it unknown. The selected
country appears in the beer details.

The API exposes supported ISO 3166-1 alpha-2 codes at `GET /api/country` and
accepts `countryCode` in beer POST, PUT, and PATCH requests. Codes are trimmed,
normalized to uppercase, and validated against that list. Beer responses include
the nullable `countryCode`. PUT clears it when omitted or empty; PATCH keeps it
when omitted or null and clears it when empty.

The `AddBeerCountry` migration adds a nullable column without changing existing
beer data. As with other migrations, it is applied automatically at API startup.

## Photo uploads

Selecting a photo in either beer or beer-log create/edit forms immediately starts
`POST /api/photo` with a multipart `photo` file. The form shows a preview and upload
status and cannot save while a selected upload is pending or failed. Retry or remove
the selection to continue. Closing the form cancels the client request and discards
its draft; a request already completed by the server is covered by orphan cleanup.

The upload returns `id`, `thumbnailUrl`, `displayUrl`, and `originalUrl`. Subsequent
beer/log POST/PUT requests use a multipart text `photoId`, not a file. PUT keeps
the current photo if `photoId` and `removePhoto` are omitted; `removePhoto=true`
clears it. Combining removal with a photo ID is invalid. An unknown, expired, or
already-attached ID is rejected; attachment and the entity save are transactional.
An unattached ID expires 24 hours after upload. Failed entity saves do not discard
the upload, provided it has not expired.

Magick.NET validates image content, not the browser's MIME label. JPEG, PNG, WebP,
GIF, AVIF, HEIC, and HEIF inputs are supported, up to 10 MB and 50 megapixels, with
each dimension at most 20,000px. Processing concurrency and native resources are
bounded. Excess concurrent uploads return 429 rather than queueing unbounded data.
Corrupt or unsupported input returns 400.

Each photo has three database variants:

- `thumbnail`: WebP, at most 320px on its longest edge, used by lists.
- `display`: WebP, at most 1600px on its longest edge, used by details and previews.
- `original`: unchanged original bytes, available as a download.

Derivatives preserve aspect ratio, never upscale, apply orientation, convert to
sRGB, and strip metadata. Animated files use a static first-frame derivative.
Originals retain their metadata, including possible GPS coordinates, and animation.
Beer/log responses expose `photoUrl` (display), `thumbnailUrl`, and
`originalPhotoUrl`. Fixed variant URLs use photo IDs and cache validators, so
replacement does not reuse a stale URL. Existing owner-based `/photo` routes
continue to return legacy originals or redirect to the new original.

At 03:00 UTC each day, a hosted background job deletes photos uploaded more than
24 hours ago only if neither a beer nor a log references them. This includes
cancelled forms, discarded replacements, and photos detached by edits/deletion.
Daily timing means abandoned uploads normally remain for 24-48 hours. No beer or
log is deleted by this job. Successful execution state is stored in SQL Server;
startup catches up after downtime and failures retry in five minutes. Database
coordination protects cleanup and attachment from racing and overlapping workers.

`AddPhotoAssets` is additive and retains legacy photo columns. A separate hosted
worker incrementally converts legacy photos on startup and once a day. It checks
the source again before attaching, so concurrent edits are not overwritten.
Unconvertible originals remain accessible and conversion failures are logged and
retried; redundant legacy columns can be removed in a future verified migration.

## Photo display

Detail pages show photos in a 4:3 frame capped at 60% of the viewport height. Photos are never cropped: portrait and panorama images are letterboxed, and the empty space is filled with a blurred, dimmed copy of the thumbnail. Tapping the photo opens a full-screen lightbox that shows the display variant immediately and crossfades to the original once it loads; if the browser cannot decode the original (for example HEIC), the display variant stays. The lightbox closes via the close button, Escape, or a tap outside the image, and offers **Original herunterladen**. Form previews use the same frame without the lightbox.
