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

## Image Generation

`POST /api/images` accepts `multipart/form-data`. Send `templateId` as a text
field and one part per parameter of the caller's template. Use each parameter's
GUID as the field name. Send text as a string and images as file parts.
Templates without parameters require only `templateId`.

The API accepts up to four files of 5 MiB each, with 128 KiB for text and
multipart overhead. It checks the same formats and dimensions as asset uploads.
Use `<Image Source="{DynamicResource Parameter_Photo}" />` for an image
parameter named `Photo`. The API matches the uploaded file by parameter ID
and uses the declared name for the resource. The file is available only
during generation and is never saved as a reusable asset. Draft previews
have no uploaded parameter images. Text parameters still use `[[Name]]`.

## Render Boundaries

Draft previews and generated PNGs use the AXAML root element's `Width`
and `Height` attributes. Both are required, in whole pixels from 1 to 4096.
Their product cannot exceed 8,294,400 pixels (3840 x 2160). Invalid sizes
return HTTP 400 (`render_size_invalid`). Encoded PNGs are limited to 5 MiB.

Previews and generated images use Inter by default. To select another
bundled font, set `FontFamily` in AXAML.

| Font | `FontFamily` value |
| --- | --- |
| Inter | `fonts:Inter#Inter` |
| Roboto Condensed | `avares://Fonts.Avalonia.RobotoCondensed/Assets#Roboto Condensed` |
| Oswald | `avares://Fonts.Avalonia.Oswald/Assets#Oswald` |
| Manrope | `avares://Fonts.Avalonia.Manrope/Assets#Manrope` |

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

The [image resource resolver](../../src/api/TP.Application/Rendering/ImageResourceResolver.cs)
combines saved assets and decoded image parameters into one case-sensitive
dictionary. Templates cannot declare local `x:Key` values starting with
`Asset_` or `Parameter_`.
The shared in-process Avalonia renderer registers the bitmaps in the current
window before attaching the control and disposes them when the render finishes.

Rendering is serialized. Once a synchronous render starts, cancellation cannot
interrupt it. Treat AXAML as untrusted. The current renderer has no sandbox or
hard time or memory limits. See [product safeguards](../product.md#required-safeguards).
