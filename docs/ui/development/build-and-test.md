# UI Commands

Run from `src/ui/` after [local setup](../../getting-started.md).
Use `npm.cmd` in PowerShell.

```powershell
npm.cmd run build
npm.cmd test -- --watch=false
```

See [package scripts](../../../src/ui/package.json) and
[build configuration](../../../src/ui/angular.json) for supported targets.
When serving a production build locally, add the
[runtime configuration](configuration.md) to the build output and use an
origin matching the registered redirects. Hosted publication supplies its own
configuration through the [deployment workflow](../../operations/deployment.md).
