# Current Architecture

Tempics is an Angular frontend backed by an Azure Functions API. The browser
owns interaction. The API enforces user ownership and orchestrates storage and
Avalonia rendering. See [Product target](product.md) for planned capabilities.

Draft preview renders unsaved AXAML without persisting an image. Image generation
uses a saved template and retains the PNG in private storage. See
[API architecture](api/architecture.md) for rendering and persistence boundaries.

Application data, Function host storage, and UI hosting use separate accounts.
Application sign-in, runtime storage access, and deployment use separate
identities. See [operations](operations/README.md) for environment setup.

- [UI architecture](ui/architecture.md)
- [Local setup](getting-started.md)
