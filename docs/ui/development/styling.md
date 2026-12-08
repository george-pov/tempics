# UI Styling

- Use component-scoped SCSS and reuse
  [shared tokens and layout utilities](../../../src/ui/src/styles/).
  Let the app layout own the outer container and main landmark.
- Use semantic local classes, app-prefixed global classes, and is- or
  has-prefixed state classes. Keep nesting shallow and layouts mobile-first.
  Prefer normal flow, flexbox, and grid for layout.
- Define the Material theme once through its supported Sass API.
  Style shared controls through supported APIs and app-owned wrappers.
  Avoid private selectors and new deep overrides.
- Keep fonts local with their [provenance](../../../src/ui/public/fonts/).
- Preserve contrast, focus, keyboard access, zoom, narrow layouts, and reduced
  motion. Use text or another cue alongside status colors.

Check shared controls in [Component Lab](component-lab.md).
