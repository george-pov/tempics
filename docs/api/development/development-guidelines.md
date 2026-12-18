# API Development Standards

Use .NET nullable checking, clear contracts, inward dependencies, cancellation,
and explicit resource ownership. Current boundaries are in
[architecture](../architecture.md).

## Code And Boundaries

- Always follow the [shared method design principles](../../development/method-design.md)
  for SLAP, method decomposition, and the Stepdown Rule.
- Use braces for every C# `if` body, even for a single statement. Put each
  brace on its own line and indent the body.
- Prefer small types, immutable records, constructor injection, and pure mapping.
- Put business concepts, invariants and decisions in Domain, even when a single
  use case needs them. Reuse alone does not make a model a domain concept.
  Keep workflow, transport and provider details outside Domain.
- Model absence explicitly; do not suppress nullable warnings without evidence.
- Define interfaces for external capabilities or meaningful alternatives,
  not automatically for every class.
- Keep I/O async; do not block tasks with `.Result`, `.Wait()`, or
  `.GetAwaiter().GetResult()`. Pass cancellation through the call chain.
- Use `TimeProvider` for time-dependent behavior.
- Keep endpoints thin and transport types at the host. Bind focused options;
  validate application-owned configuration rules at startup when needed, and
  avoid scattered environment-variable reads.
- Give each handler one use case. Separate state-changing operations from queries.
- Define application-owned ports; keep SDK/framework types and lifetimes in adapters.
- Bound retries to operations safe to repeat. Provision resources outside request
  paths and prefer managed identity where supported.

## Rendering And Errors

- Limit request sizes and treat caller-supplied AXAML as untrusted.
  See [render boundaries](../architecture.md#render-boundaries).
- Clean up native rendering resources deterministically.
- Honor queued cancellation without claiming synchronous render preemption.
- Map failures safely and consistently; do not turn cancellation into an
  ordinary render failure.
- Keep exception details, paths, credentials, and provider payloads out of responses.

## Logs And Dependencies

- Use structured events, safe correlation IDs, durations, and outcomes.
- Never log tokens, authorization headers, template/image contents, connection
  strings, or sensitive values.
- Prefer existing capabilities before adding dependencies; keep provider
  packages at adapter/host boundaries.

See [naming](naming-conventions.md), [testing](testing.md), and
[product requirements](../../product.md) for planned capabilities.
