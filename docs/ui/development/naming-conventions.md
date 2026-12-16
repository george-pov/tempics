# UI Naming

- Use kebab-case filenames, one primary concept per file, and colocated
  `.spec.ts` files. Group files by owner within each feature.
- Use app-prefixed kebab-case selectors. Use PascalCase for types and camelCase
  for functions and members.
- Name by role or behavior. Avoid catch-all names and default component,
  service, interface, or type suffixes.
- Omit `Model` and `.model` suffixes. Use `Request` and `Response` for transport
  envelopes. For example, put `SaveTemplateRequest` in `save-template-request.ts`.
  See [model placement](development-guidelines.md#models-and-type-safety).
- Default to at most 24 characters. Use 25 to 28 only when clearer. The limit
  for repo-owned names is 28 characters. Preserve required external spelling.
- Use affirmative boolean names. Mark stable members readonly and template-only
  members protected. Keep renames tied to functional work.

## Variables and signals

Use `markup` for AXAML content and `template` for the template as a whole.
Preserve API field names such as `template` when mapping requests and responses.

| Role | Pattern | Example |
| --- | --- | --- |
| Form control | `*Control` | `markupControl` |
| Reactive field value | `*Value` | `markupValue` |
| Validation message | `*Error` | `markupError` |
| RxJS subscription | `*Subscription` | `previewSubscription` |
| HTTP request body | `*Request` | `CreateParameterRequest` |
| Workflow state type | `*State` | `ParameterListState` |
| Active operation | `is*` | `isSaving` |
| Available action | `can*` | `canDelete` |
| Presence or condition | `has*` | `hasPendingChanges` |
| Static data constant | `UPPER_SNAKE_CASE` | `SAMPLE_MARKUP` |

Name state signals for their contents, as in `parameterList().state`.
Use a verb for methods that perform an action, such as `discardChanges()`.

## Components

Reserve `Page` for routed screens. Use it in the class, filenames and selector,
but omit it from the folder name. For example, `ImageListPage` lives in
`image-list/` and uses the selector `app-image-list-page`.

Convert the class name to kebab-case and use the same stem for TypeScript,
template and style files, as in `image-list-page.ts`, `image-list-page.html`
and `image-list-page.scss`.

Choose names that describe what each component does.

| Role | Example |
| --- | --- |
| Screen for viewing a saved image | `ImageViewerPage` |
| Temporary render of unsaved markup | `DraftPreview` |
| Form for editing template details | `TemplateForm` |
| Dialog for adding or renaming a parameter | `ParameterNameDialog` |
| Fields for entering parameter values | `ParameterValueFields` |
| Component Lab demonstration | `TextFieldLab` |
