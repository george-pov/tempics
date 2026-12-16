# API Architecture

The [solution](../../src/api/Tempics.slnx) uses an Azure Functions isolated
worker. Publish and run `TP.Host`, which owns startup, configuration, and
dependency registration. `TP.AzureFunctions` contains the HTTP triggers and
authentication. The application owns use cases and ports. Adapters implement
those ports and contain provider and rendering framework dependencies.

Domain owns template field validation and generated image naming.
Application uses Domain to apply those rules. Storage restores saved templates
using the fields as stored so older templates can still be read.

Every user-data operation must derive ownership from the authenticated identity.
Keep stored images private and serve them through owner-authorized API requests.

The API detects PNG, JPEG, WebP and BMP uploads from their bytes and
re-encodes a static image in the same format. Assets are limited to 2048
pixels per side and 5 MiB before and after encoding. Each user and key
identifies one blob in `template-assets` regardless of format. The blob
content type identifies the format. Listing reads dimensions from metadata.
AXAML previews and generated images remain PNG.

## Render Boundaries

Draft previews and generated images resolve uploaded assets from the
original AXAML before rendering. Reference a key such as `Logo` with
`<Image Source="{DynamicResource Asset_Logo}" />` in the Avalonia namespace.
Keys are case-sensitive. Each render reads up to four distinct keys once
each for the authenticated user. Text parameters cannot select assets.
Saving a template does not require its assets to exist.

Invalid or missing references return HTTP 400 (`asset_reference_invalid`).
An unavailable asset store returns HTTP 503 (`asset_unavailable`).
Blob Storage configuration is required at startup. Previews without asset
references make no asset storage requests.

The shared in-process Avalonia renderer registers each resolved bitmap as
`Asset_<key>` in the current window before attaching the control and
disposes the bitmaps when the render finishes.

Rendering is serialized. Once a synchronous render starts, cancellation cannot
interrupt it. Treat AXAML as untrusted. The current renderer has no sandbox or
hard time or memory limits. See [product safeguards](../product.md#required-safeguards).
