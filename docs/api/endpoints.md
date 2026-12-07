# API Endpoints

## Responses

All endpoints require `Authorization: Bearer <access-token>` and the delegated
`Images.Render` scope.

| Status | Contract |
| --- | --- |
| 401 | Missing/invalid token; WWW-Authenticate: Bearer; no-store; middleware writes no error body. |
| 403 | Valid token without the exact scope; no-store; middleware writes no error body. |

The browser calls the configured API directly. CORS must allow its exact origin
and Authorization header; the Functions host handles preflight. Function keys
alone grant no access.

See [authentication](authentication.md), [local setup](../getting-started.md),
and [hosted verification](../operations/manual-api-deployment.md#verify-the-hosted-function).

## Render Preview

`POST /api/renders/preview` consumes exactly one case-sensitive JSON member,
`{ "template": "..." }`. The entire JSON body must contain at most
2,048 bytes, and template text must be nonblank and at most 2,048 UTF-16 code
units. JSON overhead and escaping count toward the body limit.
Unknown or duplicate members, other value types, and malformed JSON are rejected.
The route renders the current unsaved AXAML in the Function process with the
same Avalonia renderer used for saved image generation. It does not read
template storage or persist an image. A preview failure does not prevent
saving a valid template through `POST /api/templates`.

| Status | Contract |
| --- | --- |
| 200 | Raw `image/png`, 1200 x 630 pixels, at most 5 MiB, `Cache-Control: no-store`, no attachment filename. |
| 400 | `application/problem+json` with code `preview_invalid` for a malformed request or blank template. |
| 413 | `application/problem+json` with code `preview_too_large` for a body above 2,048 bytes or template text above 2,048 UTF-16 code units. |
| 500 | `application/problem+json` with code `preview_failed` for AXAML or rendering failure. |

All preview responses use `Cache-Control: no-store`. The existing bodyless
bearer `401`/`403` behavior applies. Problem responses include a correlation ID
but no AXAML, internal path, or secret. Cancellation propagates without an
application-defined status. The shared renderer serializes preview and generation
work and cannot preempt synchronous rendering after dispatch. See the
[render boundaries](architecture.md#render-boundaries).

## Saved Templates

The API derives ownership from the validated Entra `oid`. Request bodies cannot
set `userId`. The save routes store AXAML as text without rendering it.

| Route | Request | Success |
| --- | --- | --- |
| `POST /api/templates` | JSON `{ "name": "...", "template": "..." }` | `201 Created`, `{ "id": "guid", "name": "trimmed name" }`, and `Location: /api/templates/{id}`. |
| `GET /api/templates` | No query parameters. | `200 OK`, `{ "items": [{ "id": "guid", "name": "..." }] }` with every template owned by the caller. |
| `GET /api/templates/{id}` | Template GUID in the path. | `200 OK`, `{ "id": "guid", "name": "...", "template": "exact saved text" }`. |
| `PUT /api/templates/{id}` | Existing template GUID and full JSON `{ "name": "...", "template": "..." }`. | Bodyless `204 No Content`; the ID and owner stay the same. |
| `DELETE /api/templates/{id}` | Existing template GUID and no body. | Bodyless `204 No Content`; the row is permanently removed. |

On create and update, names are trimmed and must contain 1 to 100 characters
from `A-Z`, `a-z`, `0-9`, ASCII space, `-`, and `_`. Templates saved under the
previous name rules remain readable and usable for image generation, and
require a valid name when updated. Template text must contain a non-whitespace
character and can contain at most 16,384 UTF-16 code units. Its content is
preserved exactly. Duplicate names are allowed. POST generates each ID and
inserts a new row. PUT replaces both fields of an existing owner row; it never
creates a row. DELETE removes only an existing owner row. Deleted templates
have no recovery endpoint.

The list contains IDs and names, never template text. The adapter reads all
provider pages before returning one response. The expected scale is about 1,000
templates per user; response size grows with the user's template count. A list
is not a snapshot of concurrent inserts.

Malformed JSON, unknown POST or PUT fields, invalid names or GUIDs, and a
nonempty DELETE body return `400`. Template text above 16,384 UTF-16 code units
or a POST or PUT JSON body above 128 KiB returns `413`. Detail, update, and
delete return the same `404` for an absent ID and another user's ID. Repeating
DELETE after removal returns `404`. Storage unavailability or provider failures
return `503`; other failures return `500`.
These are problem responses with a safe code and correlation ID. They contain no
stored text, user IDs, provider details, or credentials. Every template response
uses `Cache-Control: no-store`; authentication failures retain the `401` and `403`
behavior described [above](#responses).

Shared API exception middleware maps thrown template input and storage failures
to these problem responses. The routes return explicit validation and 404
results.

PUT has no revision or conditional request header. Concurrent successful
updates use last-write-wins behavior. Callers coordinate edits and retries;
retrying a PUT may overwrite a newer change. If DELETE removes the row before
an update writes, that update returns `404`. Detail GET keeps the same JSON
and headers.

## Generated Images

`GET /api/images` uses the same bearer token and `Images.Render` scope as
`GET /api/templates`. It returns `200 OK` and `Cache-Control: no-store`:

```json
{
  "items": [
    {
      "id": "7c2e753e-96ab-4d18-933f-b527f427e6a4",
      "filename": "Event-invitation.png",
      "createdUtc": "2026-10-31T21:05:30+00:00",
      "templateName": "Event invitation"
    }
  ]
}
```

The list contains the caller's image metadata, newest first, with image ID
breaking ties. An owner with no records gets `{"items":[]}`. Storage failures
return a generic `500` problem response with a correlation ID.
Generated filenames replace spaces in the saved template name with hyphens
and append the image ID, generation time in UTC, and `.png`.

`POST /api/images` uses the same bearer scope and cache policy. Send a saved
template ID as `{"templateId":"<guid>"}` in a JSON body of at most 1,024 bytes.
Invalid input returns `400` and an oversized body returns `413`. A valid
request returns `503` (`image_unavailable`) when Blob Storage is unconfigured.
The API returns the same `404` for a missing or different owner's template
and returns `201` with one image summary
after it stores the PNG and metadata. If the request outcome is uncertain,
check the Images list before submitting again. A second successful request
creates a separate image.

`GET /api/images/{id}/content` uses the same bearer scope and cache policy.
Pass the generated image's GUID. On `200`, the body is the stored `image/png`.
`Content-Disposition` supplies the download filename and is exposed to the UI.
An invalid ID returns `400`. A missing image, a missing blob, and an image owned
by another user all return `404` with code `image_not_found`. Unconfigured Blob
Storage returns `503` with code `image_unavailable`.
