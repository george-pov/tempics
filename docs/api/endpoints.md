# API Endpoints

Use the Function handlers and their tests as the source for routes, request and
response shapes, limits, and status codes.

- [Draft rendering](../../src/api/TP.AzureFunctions/Rendering/)
- [Saved templates](../../src/api/TP.AzureFunctions/Templates/)
- [Template parameters](../../src/api/TP.AzureFunctions/Parameters/)
- [Generated images](../../src/api/TP.AzureFunctions/Images/)
- [HTTP tests](../../src/api/Tests/TP.AzureFunctions.Test/)

## Responses

Use a delegated bearer token from the configured [Entra application](authentication.md).
A 401 indicates a missing or invalid token. A 403 indicates a valid token without
the required scope. For direct browser calls, configure CORS for the exact UI
origin and allow the Authorization header.

Template parameters have stable IDs. The API checks for case-sensitive name
duplicates within an owned template before create and rename. These checks
and writes are separate, so concurrent requests can claim the same name.
Parameter names are managed independently of AXAML and image generation.

## Write Recovery

If template creation or image generation returns an uncertain result, check the
relevant list before retrying. Another successful submission creates a separate
item. Coordinate concurrent template edits because updates use last-write-wins.
