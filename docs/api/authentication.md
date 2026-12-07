# API Authentication

All HTTP Functions require an Entra v2 API access token with delegated
`Images.Render` scope, including the saved-template routes. This applies locally
and in Azure.

Microsoft.Identity.Web validates signature, issuer, audience, and lifetime.
The worker additionally checks tenant, v2 token version, a nonempty GUID user
object ID, and the exact delegated scope. App-only roles do not substitute.

`AuthorizationLevel.Anonymous` disables the Functions key gate; worker
middleware still enforces bearer authentication. Function keys grant no access.
See [responses](endpoints.md#responses) and [auth source](../../src/api/TP.AzureFunctions/Auth/).

## Configuration

Set these under Values in ignored API `local.settings.json`, or as Function
App settings:

| Setting | Value |
| --- | --- |
| `Auth__Instance` | External authority host, HTTPS with trailing slash. |
| `Auth__TenantId` | External tenant GUID. |
| `Auth__ClientId` | API client ID GUID, not the SPA or deployment identity. |
| `Auth__Issuer` | Exact issuer from v2 OpenID discovery. |
| `TemplateStore__TableServiceUri` | Absolute HTTPS table service URI for identity-based storage access. |
| `TemplateStore__ConnectionString` | Alternative connection-string mode; use `UseDevelopmentStorage=true` for local Azurite. |
| `TemplateStore__CreateResourcesIfMissing` | Optional startup creation of the `Templates` and `Images` tables. Defaults to `false`. Use `true` only for deliberate local bootstrap. |
| `BlobStore__BlobServiceUri` | Absolute HTTPS Blob service URI for identity-based access to `generated-images`. |
| `BlobStore__ConnectionString` | Connection-string mode for Blob Storage. Takes precedence over the service URI. |
| `BlobStore__CreateResourcesIfMissing` | Optional startup creation of the private `generated-images` container. Defaults to `false`. Use `true` for local bootstrap. |

Auth settings are validated at startup. The template client uses a nonblank
connection string when present; otherwise it uses the table service URI with
`DefaultAzureCredential`. Supply one usable storage setting per environment.
If both are set, the connection string takes precedence. Template storage has
no custom configuration validation; administrators own these settings, and
malformed values surface through configuration binding, URI parsing, or the
storage SDK.

`AzureWebJobsStorage` serves the Functions host. Hosted Bicep supplies the
application-data service URIs and managed identity grants, provisions the
tables and container, and leaves both startup creation switches off. Shared
Key is disabled in the hosted application-data account.

Read the issuer from discovery; its host can differ from
the UI authority. The v2 audience is the API client ID; the SPA requests the
full exposed scope URI.

Use [Entra setup](../operations/entra-setup.md) to obtain values and
[local setup](../getting-started.md) or [infrastructure](../operations/infrastructure.md)
to supply them. Keep real IDs, hosted URLs, and tokens out of tracked examples.

Fixture tests do not prove hosted sign-in, consent, or CORS.
Use [deployment verification](../operations/deployment.md#verify-the-applications).
