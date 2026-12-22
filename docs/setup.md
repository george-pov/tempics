# Setup and Configuration

[Run locally](#run-locally) or [set up Azure](operations.md#initial-environment-setup).

## Prerequisites

On Windows, use PowerShell 7, Node.js 24, npm 12, the .NET 10 SDK,
Azure Functions Core Tools v4 and
[Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-install-azurite).

## Runtime configuration

### Authentication

Use the API and SPA [Entra registrations](operations.md#entra-registrations) for
your environment and an account with access. Even local API requests
require a delegated Entra v2 access token.

### API

Set these fields under `Values` in `local.settings.json`
([example](../src/api/TP.Host/local.settings.example.json)).
[Azure provisioning](operations.md#azure-infrastructure) reads the same fields.

| Setting | Value |
| --- | --- |
| `Auth__Instance` | External tenant authority host, HTTPS with a trailing slash. |
| `Auth__TenantId` | External tenant ID. |
| `Auth__ClientId` | API registration's client ID (token audience). |
| `Auth__Issuer` | Exact issuer from v2 OpenID discovery. Its host can differ from the authority. |

### UI

The browser loads `/config.json` before sign-in
([example](../src/ui/config.example.json)). This file is public.
Never include credentials, tokens or connection strings.

| Setting | Value |
| --- | --- |
| `auth.clientId` | SPA registration's client ID. |
| `auth.authority` | Tenant authority URL. |
| `auth.apiScopes` | Array containing the full delegated `Images.Render` scope URI. |

Both redirects must match the [registered URLs](operations.md#redirects-and-cors).
For Azure, set `environment` to the target and `apiBaseUrl` to `functionAppUrl`
plus `/api`. Supply the full JSON through the
[GitHub environment](operations.md#github-environment-variables).

### Storage

`AzureWebJobsStorage` serves the Functions host. The API uses Tables and Blobs.

- With the local defaults, the API creates missing tables and private
  containers in Azurite. Custom accounts need credentials and an explicit
  `BlobEndpoint` in the Blob connection string.
- In Azure, use managed identity with `TemplateStore__TableServiceUri` and
  `BlobStore__BlobServiceUri`. Use connection strings only with Azurite.
  A nonblank connection string overrides managed identity for that service.

## Run locally

Run each service in a separate terminal from the repository root.
Stop it with Ctrl+C.

### Create configuration files

Copy the examples only if the local files are missing.

```powershell
if (-not (Test-Path src/api/TP.Host/local.settings.json)) {
    Copy-Item src/api/TP.Host/local.settings.example.json src/api/TP.Host/local.settings.json
}
if (-not (Test-Path src/ui/public/config.json)) {
    Copy-Item src/ui/config.example.json src/ui/public/config.json
}
```

Replace the [API](#api) and [UI](#ui) placeholders in the copies.
Keep real settings out of source control. If you change ports, update
`apiBaseUrl`, CORS and the registered redirects together.

### Start Azurite

Skip this step if Azurite is already running on ports 10000-10002.
Visual Studio may start it automatically.

```powershell
$azuriteData = Join-Path $env:LOCALAPPDATA 'Tempics/Azurite'
New-Item -ItemType Directory -Path $azuriteData -Force | Out-Null
azurite --location $azuriteData
```

### Start the API

```powershell
dotnet restore src/api/Tempics.slnx
Set-Location src/api/TP.Host
func start --port 7159 --cors http://localhost:4200
```

### Start the UI

```powershell
Set-Location src/ui
npm.cmd ci
npm.cmd start
```

## Verify the application

1. Open [Tempics](http://localhost:4200) and sign in.
2. Go to **Templates > Add Template**. Rename the draft to `Test invitation`,
   preview it and save it.
3. Under **Images > Generate image**, select `Test invitation` and generate a
   PNG. Confirm that the viewer shows "You are invited".

### Optional rendering checks

Add a text parameter `Name` and an image parameter `Photo`. Use
`Text="[[Name]]"` on a `TextBlock` and `Source="{DynamicResource Parameter_Photo}"`
on an `Image`. Preview shows the literal token and a placeholder. Save and
generate with both values. For a saved asset named `Logo`, use
`Source="{DynamicResource Asset_Logo}"` in both modes.

To check bundled fonts, set `FontFamily` on a `TextBlock` and preview again.

| Font | AXAML value |
| --- | --- |
| Inter (default) | `fonts:Inter#Inter` |
| Roboto Condensed | `avares://Fonts.Avalonia.RobotoCondensed/Assets#Roboto Condensed` |
| Oswald | `avares://Fonts.Avalonia.Oswald/Assets#Oswald` |
| Manrope | `avares://Fonts.Avalonia.Manrope/Assets#Manrope` |

## Troubleshooting

| Problem | What to check |
| --- | --- |
| API startup | Azurite, storage settings and the four `Auth__` values. |
| UI startup | `/config.json` returns `application/json` without a redirect. The callback origin matches the UI. |
| Sign-in | Registered redirects, user flow and account access. |
| Failed requests | `apiBaseUrl` matches the API port. CORS allows only the exact UI origin. |
| HTTP 401 | Token audience, tenant, issuer and expiry. |
| HTTP 403 | Consent and the delegated `Images.Render` scope. |

See the [API](development.md#build-and-test-the-api) and
[UI](development.md#build-and-test-the-ui) build and test commands.
