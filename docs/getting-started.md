# Run Locally

Use PowerShell 7, Node 24/npm 12, .NET 10 SDK, Functions Core Tools v4, and
[Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-install-azurite).
You also need [Entra registration values](operations/entra-setup.md) and a permitted
account. Local requests require real API access tokens; there is no auth bypass.

## Configure

Create `src/api/TP.AzureFunctions/local.settings.json` only if absent:

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "TemplateStore__ConnectionString": "UseDevelopmentStorage=true",
    "TemplateStore__CreateResourcesIfMissing": "true",
    "BlobStore__ConnectionString": "UseDevelopmentStorage=true",
    "BlobStore__CreateResourcesIfMissing": "true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "Auth__Instance": "https://tenant.example.test/",
    "Auth__TenantId": "11111111-1111-1111-1111-111111111111",
    "Auth__ClientId": "22222222-2222-2222-2222-222222222222",
    "Auth__Issuer": "https://tenant.example.test/tenant-id/v2.0"
  }
}
```

Replace all four auth fixtures with your API settings; see
[authentication](api/authentication.md#configuration). Preserve existing settings.
The table settings connect to the local Azurite Table service and create the
`Templates` and `Images` tables when the API starts. Supply the connection string
for this local setup. It takes precedence when both storage settings are present.
The blob settings connect to Azurite and create the private `generated-images`
container during startup. For a custom Azurite account, configure the Blob
connection string with its account credentials and explicit `BlobEndpoint`.
Hosted Bicep supplies both service URIs and provisions the tables and container.

From `src/ui/`, create the UI configuration only if absent:

```powershell
if (-not (Test-Path public/config.json)) {
    Copy-Item config.example.json public/config.json
}
```

Fill in the SPA auth values using the [configuration reference](ui/development/configuration.md).
Keep the local API at `http://localhost:7159/api` and both registered redirects
at `http://localhost:4200/`. Both settings files stay local; fixture IDs cannot sign in.

## Start

Visual Studio 2026 starts Azurite for the API debug session through
`src/api/TP.AzureFunctions/Properties/serviceDependencies.local.json`. For
`func start`, check ports 10000-10002 and their owning process. Start Azurite
with the command below if it is not running. Run the API and UI from the
repository root in separate terminals.

Storage emulator check:

```powershell
Get-NetTCPConnection -LocalPort 10000,10001,10002 -State Listen -ErrorAction SilentlyContinue |
    Select-Object LocalPort, OwningProcess
```

Start Azurite only if it is not already running:

```powershell
$azuriteData = Join-Path $env:LOCALAPPDATA 'Tempics/Azurite'
New-Item -ItemType Directory -Path $azuriteData -Force | Out-Null
azurite --location $azuriteData
```

API:

```powershell
dotnet restore src/api/Tempics.slnx
Set-Location src/api/TP.AzureFunctions
func start --port 7159 --cors http://localhost:4200
```

UI:

```powershell
Set-Location src/ui
npm.cmd ci
npm.cmd start
```

Open `http://localhost:4200/` and sign in. Save a template under Templates,
then open Images, choose **Generate image**, and select the saved template.
After confirmation, reopen Images to see the generated filename.
Stop processes with Ctrl+C in their own terminals.

If ports change, align the API URL, exact CORS origin, and registered redirects.
There is no API proxy.

## If It Fails

- Startup error: check JSON and its response content type.
- API startup: check auth settings, the template storage setting, and Azurite.
- Sign-in: check registration, redirect, user-flow link, and account access.
- Browser request: check the API port and CORS.
- 401/403/500: see [API responses](api/endpoints.md#responses).

Build/test references: [API](api/development/build-and-test.md),
[UI](ui/development/build-and-test.md).
