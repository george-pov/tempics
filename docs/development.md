# Development Standards

Apply the [shared standards](#shared-standards) to all code. See
[API development](#api-development) and [UI development](#ui-development)
for specific conventions and build commands.

## Shared standards

### Design principles

- **Simplicity (KISS).** Choose the simplest solution that meets current
  requirements and respects the [architecture](architecture.md).
- **YAGNI.** Defer abstractions, state and configuration until needed.
- **Single responsibility.** Give each component one reason to change.
- **Separation of concerns.** Keep business decisions separate from
  presentation and I/O.
- **High cohesion and low coupling.** Group behavior that changes together.
  Limit dependencies to what each component needs.
- **DRY.** Give each rule one source of truth. Similar code can stay
  separate when it represents different rules.

### Method design

- **Single Level of Abstraction Principle (SLAP).** Keep statements in a
  method or function at the same level of detail. Let the high-level
  method describe the steps.
- **Decomposition.** Give each method one purpose. Extract distinct steps
  even when they have one caller. Keep simple expressions inline when
  extraction adds no clarity.
- **Stepdown Rule.** Start with the high-level operation. Place the methods
  it calls below it in call order. Place shared helpers below their callers.
- **Explicit intent.** Name each method for the result or effect its caller
  expects.
- **Simple control flow.** Use guard clauses and early returns to avoid
  deep nesting.

### Naming

Use one term per concept. Name types by role and actions with verbs. Use
affirmative boolean names. Avoid catch-all names such as Manager, Processor,
Data, Info, Helper, Utils or Common. Keep one primary concept per file.

Keep identifiers to 24 characters by default. Allow up to 28 only when it
improves clarity. Preserve required external and compatibility spellings. See
[API testing](#api-testing) for test method exceptions.

### Testing

- Test one observable outcome at a time with as many assertions as it needs.
  Check structure, styling or visibility only when the requirement depends on it.
- Keep tests independent of execution order, shared mutable state and
  implementation details. A refactor that preserves behavior should leave
  the tests meaningful.
- When an API contract changes, verify both the server behavior and the
  client's requests and response handling. Keep live checks separate from
  unit tests.

## API development

Follow the [backend architecture](architecture.md#backend-architecture).

### C# conventions

- Always brace `if` bodies. Put each brace on its own line and indent the body.
- Prefer small types, immutable records, constructor injection and pure mappings.
- Enable nullable checks, model absence explicitly and justify suppressions.
- Separate commands from queries. Keep each handler focused on one use case.

### Dependencies and asynchronous operations

- Keep provider SDKs in HTTP functions, adapters or the host. Prefer existing
  packages. Use interfaces for external services or alternative implementations.
- Bind focused options and validate required settings at startup. Provision
  resources outside request paths. Prefer managed identity where supported.
- Use `TimeProvider` for clocks and timers. Await I/O without blocking and
  pass cancellation through the call chain.
- Limit retries to operations safe to repeat and cap the number of attempts.
- Bound request sizes and dispose of native rendering resources deterministically.

### Error handling and logging

- Handle cancellation separately from render failures. Map errors consistently.
  Keep exception details, paths, credentials and provider payloads out of responses.
- Log structured events with safe correlation IDs, durations and outcomes.
  Never log tokens, authorization headers, connection strings or user content.

### API naming

- Group namespaces by boundary and product concept. Keep provider names at
  integration boundaries. Reserve `Payload` for opaque or provider-owned data.
- Use PascalCase for types, namespaces, public members, constants, events and
  positional record parameters. Use camelCase for other parameters, locals
  and local functions, and `_camelCase` for private instance fields.
- Prefix interfaces with `I` and generic parameters with `T`. Use nouns for
  types and properties and plurals for collections without a `List` suffix.
- Use `Id`, `Utc`, `Json`, `Url`, `Api`, `OAuth`, `Axaml` and `Png`. Suffix
  task-returning methods with `Async`. Name the token `cancellationToken`.

| Role | Naming convention |
| --- | --- |
| Use case | `{Verb}{Thing}` followed by `Query`, `Command`, `Handler` or `Result` |
| HTTP | `{Function}Request`, `{Function}Response` or shared `{Resource}Response` |
| Persistence and configuration | `{Thing}Entity` and `{Scenario}Options` |
| Ports and adapters | `I{Thing}{Role}` and `{Provider}{Thing}{Role}` |

- Prefix HTTP GET functions with `Get`. For application and repository lookups,
  use `Get` for a required value, `Find` for an optional value and `List` for many.
- Reserve `Load` for preparing resources. Use `Render` for images, `Map` for
  conversions and `Handle` for use cases.
- Use `Create`, `Update`, `Delete` or `Save` for writes. Reads and `Validate`
  must never change state.
- `Parse` throws on invalid input. `TryParse` reports success.

### API testing

- Reference the project under test directly. Test Domain rules without mocks.
  Test orchestration and error mapping in the consuming projects.
- Name the class and file `<ProductionType>Tests`. Use
  `MethodName_Scenario_ExpectedBehavior` without a `Test` prefix. For generic
  entry points, the behavior may replace the method name. Test methods are
  exempt from the length limit and `Async` suffix.
- Use Moq for external dependencies. Pass real models and exceptions as inputs.
  Create shared mocks and the subject in the constructor. Arrange, act and
  assert each scenario in its test method.
- Cover request validation, safe HTTP failures, cancellation and caller scope.
  Assert calls only when the interaction is part of the contract.
- Keep unit tests independent of the Functions host, native rendering, Azure,
  Azurite, network and credentials. Verify Linux compatibility and AXAML
  isolation separately.

### Build and test the API

Run in PowerShell from the repository root. See [prerequisites](setup.md#prerequisites).

```powershell
dotnet restore src/api/Tempics.slnx
dotnet build src/api/Tempics.slnx --no-restore
dotnet test --solution src/api/Tempics.slnx
```

Confirm that tests ran. If Microsoft.Testing.Platform reports zero tests,
run the xUnit projects directly. Release avoids files held by a Debug host.

```powershell
Get-ChildItem src/api/Tests/*/*.Test.csproj -File | ForEach-Object {
    dotnet run --project $_.FullName -c Release -- -noLogo
    if ($LASTEXITCODE -ne 0) { throw "Tests failed in $($_.Name)" }
}
```

## UI development

Follow the Angular style guide and the
[frontend architecture](architecture.md#frontend-architecture).

### Angular conventions

Use standalone `OnPush` components, lazy routes, typed forms and declarative
templates. Prefer functional Angular APIs and native browser features.
Use the configured HTTP and authentication services.

### Components and organization

- Give each component its own folder with its tests, contracts and private
  types. Place children under their page or common feature. Use `./` for
  local imports and prefer `@app/` across folders.
- Move controls to `shared/components/` only when multiple features need them
  and they work without feature state or API calls. Review shared contracts
  that expose third-party types.
- Keep models in the owning feature or API resource's `models/` folder.
  Reserve `shared/models/` for contracts without a single owner.

### Types and state

- Type inputs, outputs, form controls and API boundaries explicitly. Infer
  simple locals. Handle missing entries and narrow `unknown` values.
  Do not use explicit `any` or template `$any()`.
- Name complex or repeated shapes, requests, responses and component contracts.
  Keep editor state out of API models.
- Use signals for local state and `computed` for derived values. Prefer
  `rxResource` for simple reads and explicit RxJS subscriptions for writes
  or custom cancellation. Cancel superseded work. Use `takeUntilDestroyed`
  for subscriptions that last as long as the component.
- Use unions keyed by `state` when workflow phases carry different data.
  Use framework enums or named string unions for fixed choices.
- Derive validation, hints and errors from one limit. Keep image MIME types
  and PNG validation in the shared API.

### UI naming

- Use PascalCase for types, camelCase for functions and members, and
  `UPPER_SNAKE_CASE` for static constants. Mark stable members `readonly`
  and template-only members `protected`.
- Derive kebab-case filenames and `app-` selectors from the component class.
  Only routed screens use `Page`. Omit it from the folder name.
- Avoid routine type, interface, service and component suffixes. Omit `Model`
  and `.model`. Use `Request` and `Response` for transport envelopes and
  preserve API field names at the boundary.
- Use `markup` for AXAML and `template` for the whole template.
- Use `is` for active operations, `can` for actions and `has` for presence.
- Suffix form controls with `Control`. Reserve `Value` for signals mirroring
  a control. Use `Error`, `Subscription` and `State` for validation messages,
  subscriptions and state types.

### User feedback

- Use the shared snackbar for request errors and the request error formatter
  inline. Keep the UI usable after errors.
- Give controls useful defaults. Use the default progress label for loads.
  Name other actions in progress, success and failure messages.
- Identify deletion targets, explain invalid input and say what to check
  before retrying a request that may have succeeded.

### Styling and accessibility

- Meet WCAG AA. Use semantic HTML, matching visible and accessible labels,
  clear errors, keyboard access and visible focus in logical order.
  Maintain contrast, pair status colors with another cue and support reduced motion.
- Leave the main landmark and outer container to the app layout. Use
  mobile-first layouts and local fonts with documented sources.
- Reuse layout utilities and tokens in component SCSS. Keep nesting shallow.
  Prefix global classes with `app-` and state classes with `is-` or `has-`.
- Define the Material theme once via Sass. Style controls through supported
  APIs and wrappers. Avoid private selectors and deep overrides.

### UI testing

- Test success, failure and cancellation through accessible controls.
  Test pure logic without Angular where practical.
- Fake authentication and HTTP. Cover a flow from the app shell to the API
  client. Keep expected values independent of production constants.
- Test shared controls separately. Register each in Component Lab with local
  fixtures. Check keyboard access, narrow widths and zoom at `/component-lab`.
  Keep demos in the lab and fix shared styles in the control or theme.

### Build and test the UI

From `src/ui/` in PowerShell, run `npm.cmd ci` on a fresh checkout or after
dependency changes. These checks run without signing in or starting the API.

```powershell
npm.cmd run typecheck
npm.cmd test -- --watch=false
npm.cmd run build
```

See [local setup](setup.md#run-locally) to run the app. To serve a production
build locally, add [UI configuration](setup.md#ui) to the output
and use the registered UI origin.
