# API Architecture

The [solution](../../src/api/Tempics.slnx) uses an Azure Functions isolated
worker. Keep HTTP, configuration, and authentication at the host. The application
owns use cases and ports. Adapters implement those ports and contain provider
and rendering framework dependencies.

Domain owns the template model and the rules for writing template fields.
Application uses Domain to apply those rules. Storage restores saved templates
using the fields as stored so older templates can still be read.

Every user-data operation must derive ownership from the authenticated identity.
Keep stored images private and serve them through owner-authorized API requests.
See [HTTP source and write recovery](endpoints.md).

## Render Boundaries

Draft previews and generated images use the same in-process Avalonia renderer.
Rendering is serialized. Once a synchronous render starts, cancellation cannot
interrupt it. Treat AXAML as untrusted. The current renderer has no sandbox or
hard time or memory limits. See [product safeguards](../product.md#required-safeguards).
