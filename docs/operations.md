# Operations

[Initial setup](#initial-environment-setup) | [Deployment](#deployment) |
[Verification](#verification) | [Recovery](#recovery)

## Prerequisites

Use PowerShell 7 from the repository root and sign in with GitHub CLI.
For initial setup, also sign in with Azure CLI and install Bicep. Run setup
commands one at a time in one session and stop on errors.

Initial setup requires permission to manage Entra registrations, user flows
and consent, deploy Azure resources, assign roles and administer the repository.

## Initial environment setup

### Entra registrations

Create or reuse two single-tenant registrations in the External ID tenant,
separate from the GitHub deployment identity.

1. Configure the API for v2 access tokens and expose the delegated
   `Images.Render` scope.
2. Configure the SPA for authorization code flow with PKCE. Leave client
   secrets and implicit grants disabled.
3. Link the SPA to an email/password sign-up and sign-in user flow.
   Collect email and optionally a display name.
4. Give the SPA the API scope, grant admin consent and assign users if required.

Neither app needs Microsoft Graph permissions. The API needs no client
secret, redirect URI or downstream token cache.

### Azure infrastructure

The commands below target `dev`. For production, use `bicep/prod.bicepparam`,
set the deployment name to `tempics-prod` and supply production Entra values
in `TP_API_AUTH_JSON`.

[Create the settings file](setup.md#create-configuration-files) if needed,
set the four [API authentication values](setup.md#api) for the target
environment and confirm the subscription.

```powershell
$subscriptionId = Read-Host 'Target Azure subscription ID'
az account show --subscription $subscriptionId --query '{name:name,id:id,tenantId:tenantId}' -o json

$settings = (Get-Content src/api/TP.Host/local.settings.json -Raw | ConvertFrom-Json).Values
$env:TP_API_AUTH_JSON = @{
    instance = $settings.Auth__Instance
    tenantId = $settings.Auth__TenantId
    clientId = $settings.Auth__ClientId
    issuer = $settings.Auth__Issuer
} | ConvertTo-Json -Compress

$deploymentName = 'tempics-dev'
$infraArgs = @(
    '--subscription', $subscriptionId, '--location', 'westus2', '--name', $deploymentName
    '--template-file', 'bicep/main.bicep', '--parameters', 'bicep/dev.bicepparam'
)
az deployment sub validate @infraArgs --output none
az deployment sub what-if @infraArgs --result-format ResourceIdOnly
```

Review planned changes and check role scopes in Bicep. What-If can omit
grants for new identities. Keep Shared Key and startup resource creation disabled.

```powershell
az deployment sub create @infraArgs --query properties.provisioningState -o tsv
$infra = az deployment sub show --subscription $subscriptionId --name $deploymentName --query properties.outputs -o json |
    ConvertFrom-Json
$infra
```

Confirm success, then verify the storage endpoints, tables and Function
identity grants. Check that the asset and generated image containers are private.

### Redirects and CORS

On the SPA platform, register `/redirect.html` for sign-in and `/` for
sign-out using the origin from `$infra.uiWebsiteUrl.value`. Allow that exact
origin in the Function app's CORS settings. The empty site can return 404.

Register the [localhost URLs](../src/ui/config.example.json) only for development.

### GitHub deployment identity

For production, use `bicep/github-prod.bicepparam` with `rg-tempics-prod`.

```powershell
gh api repos/george-pov/tempics/actions/oidc/customization/sub
$accessArgs = @(
    '--subscription', $subscriptionId, '--resource-group', $infra.resourceGroupName.value
    '--template-file', 'bicep/github.bicep', '--parameters', 'bicep/github-dev.bicepparam'
)
az deployment group what-if @accessArgs --result-format ResourceIdOnly
```

Match the federated subject to the repository's OIDC settings, including
immutable IDs and the target environment. Check that Website Contributor
applies only to the Function app and Storage Blob Data Contributor only
to the UI `$web` container.

```powershell
$identity = az deployment group create @accessArgs --query properties.outputs -o json |
    ConvertFrom-Json
$identity
```

Verify federation and both grants. Allow time for role propagation.

### GitHub environment variables

In **Settings > Environments**, create or select `dev` or `prod` and restrict
deployments to `main`. The deployment and application tenants can differ.

| Variable | Source |
| --- | --- |
| `AZURE_CLIENT_ID` | `$identity.clientId.value` |
| `AZURE_TENANT_ID` | `$identity.tenantId.value` |
| `AZURE_SUBSCRIPTION_ID` | `$subscriptionId` |
| `AZURE_FUNCTION_APP` | `$infra.functionAppName.value` |
| `AZURE_UI_STORAGE` | `$infra.uiStorageName.value` |
| `UI_APP_CONFIG_JSON` | Complete [UI JSON](setup.md#ui) for the target environment. The `functionAppUrl` output is `$infra.functionAppUrl.value`. |

## Deployment

### Automatic deployment

Each push to `main` deploys the API and UI independently to `dev`.
The workflows do not run tests. Run the relevant
[API](development.md#build-and-test-the-api) and
[UI](development.md#build-and-test-the-ui) checks before merging.

### Manual deployment

Both workflows deploy from `main`. Use `environment=prod` only after setting
up production resources, federation and the GitHub environment.

Run only the workflow you need. For initial setup or coordinated
authentication changes, deploy the API first.

```powershell
gh workflow run deploy-api.yml --repo george-pov/tempics --ref main -f environment=dev
```

When deploying both, wait for the API workflow to finish and
[verify the API](#verify-the-api) before deploying the UI.

```powershell
gh workflow run deploy-ui.yml --repo george-pov/tempics --ref main -f environment=dev
```

## Verification

### Verify the API

Send `POST /api/renders/preview` without a token and expect HTTP 401.
Repeat with an [API token](setup.md#authentication) and valid AXAML in the
JSON `template` field. Expect HTTP 200 and an `image/png` response.

### Verify the UI

Check that `/config.json` serves the intended [UI configuration](setup.md#ui)
as `application/json` without a redirect. Sign in, refresh the image list
and preview a template to check CORS and rendering.

All published files are public. Storage has no SPA rewrite. Direct loads
and refreshes require a published entry page for each supported route.

## Recovery

### Infrastructure

Correct inputs or templates and repeat the preview. Check storage endpoints
and identity grants. Incremental deployments can leave partial changes.
Reapply manual settings separately and restore deleted data from backups.

### Application deployment

Fix permissions or environment variables and rerun the affected workflow.
Check for partial UI uploads and stale files. For sign-in failures, see
[troubleshooting](setup.md#troubleshooting). Keep bearer authentication enabled.

To roll back, restore compatible API and UI code on `main` and restore
configuration separately. A new dispatch builds the current revision.
Production rollback requires a manual deployment. Preserve infrastructure
and application data.

## References

- [App registration](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-register-app)
- [MSAL redirect bridge setup](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/redirect-bridge)
- [API permission setup](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-access-web-apis)
- [User-flow application link](https://learn.microsoft.com/en-us/entra/external-id/customers/how-to-user-flow-add-application)
- [External ID token-version requirements](https://learn.microsoft.com/en-us/entra/external-id/customers/troubleshooting-known-issues)
