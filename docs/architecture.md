# Current Architecture

Tempics provides Entra sign-in, storage of user-owned AXAML template text,
preview of an unsaved draft, and generation of retained PNGs from saved
templates.
The intended capabilities belong in [Product target](product.md).

## Flow

Current draft -> authenticated preview request -> application handler -> shared
Avalonia renderer -> PNG. The preview path reads no saved row.

Authenticated template requests -> application handlers -> Azure Tables adapter
-> the caller's partition in the dedicated `Templates` table. Listing reads only
IDs and names; detail reads saved text; update replaces an existing owner row;
delete permanently removes one.

Authenticated image creation -> owned saved AXAML -> shared renderer -> private
PNG blob -> image metadata in the caller's partition of the `Images` table.
The image list reads metadata from that partition.
Image preview and download read the stored PNG through the owner-scoped content
endpoint.

The Angular UI owns navigation and presentation. The .NET isolated Azure
Functions API owns authentication, authorization, orchestration, and HTTP
responses.

## Boundaries

- Browser configuration is public; it contains no tokens or secrets.
- API bearer validation and scope checks authorize HTTP operations. CORS
  separately controls browser origins.
- Rendering is serialized and fixed-size. The preview route accepts a request
  body of at most 2,048 bytes with at most 2,048 UTF-16 code units of AXAML and
  renders it in the Function process. The renderer is not an AXAML
  sandbox and has no hard render deadline or separate memory limit.
- Hosted Function host/package storage, UI website storage, and application data
  storage use separate accounts. The Function managed identity accesses the
  application-data tables and generated-image container. The API derives the
  owner partition and blob name from server-side IDs.
- Runtime storage identity, application Entra identity, and GitHub publishing
  identity have separate responsibilities.

## Source And Details

- [UI architecture](ui/architecture.md): `src/ui/`.
- [API architecture](api/architecture.md): `src/api/Tempics.slnx`.
- [Operations](operations/README.md): current Bicep and workflow procedures.
- [Local setup](getting-started.md): run the application.

Repository definitions describe the deployment design, not live environment health.
