# UI Architecture

The UI owns navigation, presentation, and interaction. The API enforces
authorization and owns persistence and rendering.
[Application routes](../../src/ui/src/app/app.routes.ts) define navigation.

## Ownership

- The layout owns shared navigation and route focus. Pages own their workflows,
  request state, and cleanup.
- Shared API clients own HTTP requests and transport types. Keep them aligned
  with the [API contract](../api/endpoints.md).
- Shared controls keep Angular Material behind app-owned interfaces.
  See [Component Lab](development/component-lab.md) for working examples.

## Startup And Security

[Public runtime configuration](development/configuration.md) must load before
sign-in and routing. Keep access tokens scoped to requests within the configured
API origin and path. The browser calls the API directly, so hosted environments
must allow the exact UI origin through CORS.
