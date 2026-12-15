# UI Development Standards

Use the Angular style guide as the baseline and follow these repository conventions.

- Use strict TypeScript, standalone OnPush components, and lazy routes. Prefer
  functional Angular APIs, typed forms, and declarative templates.
- Prefer `@app/` for imports from other app folders. Use `./` for files in the
  same folder.
- Use signals for local and derived state and RxJS for asynchronous composition.
  Cancel superseded work, clean up owned subscriptions, and keep the UI usable
  after errors.
- Keep HTTP contracts aligned with the API. Use configured HTTP and
  authentication services. Browser checks complement server authorization.
- Meet WCAG AA. Use semantic HTML, labels, error descriptions, visible focus,
  keyboard access, and sufficient contrast. Keep focus and reading order aligned.
- Prefer existing browser and Angular capabilities. Keep third-party control
  internals behind app-owned interfaces. Review any shared contract that exposes
  third-party types.

## Component placement

Keep a component's TypeScript, template, styles and tests together. Put a
child used by one page in its own folder under that page. If several pages
in the same feature use it, keep it in their common feature folder.

For example, the [image generator](../../../src/ui/src/app/features/images/image-generator/)
owns its parameter fields and uses a row model from the images feature.

```text
features/images/
  image-generator/
    image-generator-page.ts
    image-generator-page.html
    parameter-value-fields/
      parameter-value-fields.ts
      parameter-value-fields.html
      parameter-value-fields.scss
  models/
    parameter-value-row.ts
```

Move a control to `shared/components/` when different features need the same
behavior and the control can work without feature-specific state or API calls.
Keep the workflow in the feature and add a [Component Lab](component-lab.md)
example for the shared control.

## Models and type safety

- Give structured API request and response bodies named types. Keep them in
  `shared/api/<resource>/models/` with the client that owns the contract.
  See the [template API models](../../../src/ui/src/app/shared/api/templates/models/).
- Use named models for structured data exchanged between components. Put
  feature-specific models in `features/<feature>/models/`, such as
  [TemplateDraft](../../../src/ui/src/app/features/templates/models/template-draft.ts).
  Keep shared control contracts with their controls and private state types
  in the component file.
- Create a local `models/` folder when needed. Reuse a model when its meaning
  matches. Give repeated anonymous shapes and complex inline types a name.
- Type boundaries explicitly and let TypeScript infer simple local values.
  Type component inputs, outputs and form controls. Use `unknown` for untrusted
  values and narrow them before use. Keep explicit `any` and template
  `$any()` out of UI code.
- Keep strict TypeScript, template checking and `noUncheckedIndexedAccess`
  enabled. Handle missing entries or express guarantees in the type, such as
  a nonempty tuple for a list that always has a first item.
- Keep editor-only states out of API models. For example, a saved
  [TemplateDetail](../../../src/ui/src/app/shared/api/templates/models/template-detail.ts)
  has a string ID. An [EditorTemplate](../../../src/ui/src/app/features/templates/models/editor-template.ts)
  also allows an unsaved draft with a null ID.

## Constants and shared choices

- Name repeated technical values and validation limits. Derive checks, hints
  and errors from the same limit. Reuse framework enums such as
  `HttpStatusCode.Conflict` when available.
- Keep values with their owner. Share a rule when consumers must agree.
  Keep contract expectations in tests independent of production values.
- Define supported image MIME types in [image-formats.ts](../../../src/ui/src/app/shared/api/image-formats.ts).
  Use `IMAGE_MIME_TYPES.png` for the MIME string and `isNonEmptyPng` to
  check the type and size of preview and saved image responses.
- Use [ActionState](../../../src/ui/src/app/shared/models/action-state.ts)
  for shared workflow phases such as `Loading`, `Ready` and `Error` in
  TypeScript and templates. Keep feature-specific states and their data
  local. Use named string literal unions for
  choices such as button appearances and
  [MessageSeverity](../../../src/ui/src/app/shared/models/message-severity.ts).
  When workflow phases carry different data, use a discriminated union
  with a `state` property. See [variables and signals](naming-conventions.md#variables-and-signals).
- Put contracts used across features or controls in `shared/models/` when
  no single API or control owns them. Keep related values together by purpose.

## Common messages

- Use [COMMON_MESSAGES](../../../src/ui/src/app/shared/common-messages.ts)
  for text that has the same meaning across components and should change
  together. Add messages as the need arises.
- For routine progress, success and failure messages, name the action and
  omit the resource when the page already makes it clear.
- Give shared controls useful defaults. Use `<app-progress-bar />` for
  ordinary loads. For other actions, bind a label such as `messages.saving`.
  Keep the visible status and accessible label in sync.
- Keep ordinary labels and actionable guidance with the feature. Identify
  what will be deleted, explain invalid input and tell users what to check
  before retrying a request that may already have succeeded.

See [naming](naming-conventions.md), [styling](styling.md), and [testing](testing.md).
