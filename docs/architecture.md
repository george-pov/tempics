# Architecture

The Angular UI handles navigation, editing and presentation. It accesses user
data through the Azure Functions API, which validates requests and enforces
ownership. See the [shared design principles](development.md#design-principles).

## Backend architecture

The API follows the dependency rule of Clean Architecture. The main project
dependencies point inward so business rules can be tested without HTTP,
Azure or Avalonia.

```text
HTTP functions --> Application --> Domain
                        ^
                        |
                     Adapters
```

- **Domain** owns business rules, even when only one use case needs them.
- **Application** coordinates use cases through handlers. It defines the
  interfaces (ports) it needs for storage and rendering.
- **Adapters** implement those ports using Azure Storage and Avalonia.
- **HTTP functions** translate requests into handler calls and map results
  to HTTP responses. Transport types stay at this boundary.
- **Isolated worker host** loads [configuration](setup.md#api)
  and connects ports to their implementations at startup.

## Frontend architecture

The UI is organized by feature. Shared clients and controls let features
reuse functionality without depending on each other's screens.

- **Core** owns [runtime configuration](setup.md#ui), authentication,
  layout and focus after navigation.
- **Features** own workflows and state. Keep drafts, selections and pending
  requests with the component that manages them. Each component cleans up
  the work it starts.
- **Shared API clients** own HTTP requests and transport types.
- **Shared controls** keep Angular Material details out of product workflows.

## Authentication and authorization

The API authenticates callers at the HTTP boundary. Every operation derives
ownership from the authenticated identity, including reads of assets
referenced by a template.

Sign-in and sign-out use redirects. Startup accepts only the redirect result
or the active account. The browser sends tokens only to the configured API
origin and path. Concurrent requests share one token request.

Interactive renewal uses a user-initiated popup to preserve drafts. Only
confirmed renewal for the original account can resume pending requests.
Canceling or navigating away stops those requests. Sign-out blocks new API
requests and discards late tokens.

## Rendering

Preview and generation share the same Avalonia renderer for consistent output.
The application layer prepares the AXAML and image resources and decides
whether to store the PNG.

- Preview renders an unsaved draft without storing the result.
- Generation uses a saved template and retains the PNG.

Templates reference reusable assets and parameters by name. A parameter is
identified by its case-sensitive name within a template. Editing, generation
and AXAML references use the same name. Uploaded parameter files last for one
generation.

Each worker serializes Avalonia renders in-process. Cancellation can stop
queued work but cannot interrupt a running synchronous render. The renderer
has no sandbox or hard time or memory limits. Treat AXAML as untrusted.

## Storage and identities

Each template row stores its parameter definitions as a JSON array alongside
the name and AXAML. Generation reads them together. For every template or
parameter edit, the API loads the owned template, applies the change and
replaces the whole row using the ETag from that read. A concurrent write
invalidates the edit so it cannot overwrite newer changes.

A separate table holds image metadata. Private blobs hold assets and generated PNGs.

Separate storage accounts isolate application data, the Functions host and
public UI files. Sign-in, runtime storage access and deployment use separate
identities so each can have its own permissions. See [operations](operations.md).
