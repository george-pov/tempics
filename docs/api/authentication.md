# API Authentication

All HTTP Functions require an Entra v2 API access token with delegated
`Images.Render` scope, including the saved-template routes. This applies locally
and in Azure.

Microsoft.Identity.Web validates signature, issuer, audience, and lifetime.
The worker additionally checks tenant, v2 token version, a nonempty GUID user
object ID, and the exact delegated scope. App-only roles do not substitute.

`AuthorizationLevel.Anonymous` disables the Functions key gate; worker
middleware still enforces bearer authentication. Function keys grant no access.
The [authentication middleware](../../src/api/TP.AzureFunctions/Auth/BearerTokenMiddleware.cs)
returns 401 for missing or invalid tokens and 403 for missing scope.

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
| `TemplateStore__CreateResourcesIfMissing` | Create missing [application tables](../../src/api/TP.TableStorage/TableStoreInitializer.cs) at startup. Defaults to `false`. Enable only for local setup. |
| `BlobStore__BlobServiceUri` | Absolute HTTPS Blob service URI for identity-based access to `generated-images` and `template-assets`. |
| `BlobStore__ConnectionString` | Connection string for Blob Storage. |
| `BlobStore__CreateResourcesIfMissing` | Create missing private image and asset containers at startup. Defaults to `false`. Enable only for local setup. |

The API validates auth settings and requires Blob Storage configuration at
startup. For each storage service, supply a connection string or an HTTPS
service URI with `DefaultAzureCredential`. A nonblank connection string
takes precedence.

`AzureWebJobsStorage` serves the Functions host. Hosted Bicep supplies the
application-data service URIs and managed identity grants, provisions the
tables and containers, and leaves both startup creation switches off. Shared
Key is disabled in the hosted application-data account.

Read the issuer from discovery; its host can differ from
the UI authority. The v2 audience is the API client ID; the SPA requests the
full exposed scope URI.

Use [Entra setup](../operations/entra-setup.md) to obtain values and
[local setup](../getting-started.md) or [infrastructure](../operations/infrastructure.md)
to supply them. Keep real IDs, hosted URLs, and tokens out of tracked examples.

Fixture tests do not prove hosted sign-in, consent, or CORS.
Use [deployment verification](../operations/deployment.md#verify-the-applications).
