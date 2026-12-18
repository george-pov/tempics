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
  transport types. Clients follow the contracts defined by the
  [HTTP functions](../../src/api/TP.AzureFunctions/).
- [`shared/components/`](../../src/ui/src/app/shared/components/) provides
  reusable controls that wrap Angular Material behind app-owned interfaces.
  Features supply data and handle the actions users take through these controls.

See [component placement](development/development-guidelines.md#component-placement)
and [Component Lab](development/component-lab.md) for examples.

The template editor sends `name` and `parameterType` (`text` or `image`) when
[adding a parameter](../../src/ui/src/app/shared/api/templates/template-api.ts).
Rename sends only `name`. The editor reports the
[image parameter limit](../api/architecture.md#template-limits) when the
API rejects another image parameter. The generator sends text values and
selected files in one [multipart generation request](../api/architecture.md#image-generation).

Save and Preview share the same [markup limit](../api/architecture.md#template-limits).
Only Save requires a template name.

New templates start at 1200 x 630 pixels. Edit `Width` and `Height` on the
AXAML root to change the [render size](../api/architecture.md#render-boundaries).
Both preview screens preserve the PNG's aspect ratio.

## Startup And Security

[Public runtime configuration](development/configuration.md) must load before
sign-in and routing. Keep access tokens scoped to requests within the configured
API origin and path. The browser calls the API directly, so hosted environments
must allow the exact UI origin through CORS.
