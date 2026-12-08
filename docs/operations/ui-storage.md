# UI Hosting Contract

Get the website address from the infrastructure outputs.
[UI Bicep](../../bicep/ui-storage.bicep) defines the storage account and
[the UI workflow](../../.github/workflows/deploy-ui.yml) owns what gets uploaded.

Static website files are public. Use a publishing identity with data access scoped
to the website container. Provisioning creates an empty site until code is
published. See [GitHub setup](github-setup.md).

Storage provides no SPA rewrite. When adding a direct route, check whether the
workflow needs an entry blob for it. After publishing, verify direct-route loads
and that configuration is served as JSON without redirects or HTML fallback.
See [deployment verification and recovery](deployment.md).
