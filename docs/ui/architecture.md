# UI Architecture

The UI owns navigation, presentation, and interaction. The API enforces
authorization and owns persistence and rendering.
[Application routes](../../src/ui/src/app/app.routes.ts) define navigation.

## Ownership

- [`core/`](../../src/ui/src/app/core/) owns application-wide infrastructure.
  It loads runtime configuration, manages authentication and provides the
  layout that handles navigation and route focus.
- [`features/`](../../src/ui/src/app/features/) groups pages by product area.
  Each page owns its workflow, request state and cleanup. Keep decisions about
  when to load, save or navigate in the feature.
- [`shared/api/`](../../src/ui/src/app/shared/api/) owns HTTP requests and
  transport types. Clients follow the [API contract](../api/endpoints.md).
- [`shared/components/`](../../src/ui/src/app/shared/components/) provides
  reusable controls that wrap Angular Material behind app-owned interfaces.
  Features supply data and handle the actions users take through these controls.

See [component placement](development/development-guidelines.md#component-placement)
and [Component Lab](development/component-lab.md) for examples.

Generate Image reads the selected template's parameter names and requires a
nonblank value for each before submission. The values stay in the page form and
are discarded when the selection changes or the page closes. The current image
create request sends only the template ID; parameter values do not affect the
rendered PNG yet.

## Startup And Security

[Public runtime configuration](development/configuration.md) must load before
sign-in and routing. Keep access tokens scoped to requests within the configured
API origin and path. The browser calls the API directly, so hosted environments
must allow the exact UI origin through CORS.
