# API Testing

Each [test project](../../../src/api/Tests/) directly references its production
project. Use `<ProductionType>Tests` for the test class and filename. Follow
the shared [testing principles](../../development/testing.md) and
[test commands](build-and-test.md).

- Exercise production behavior within the test project's own source project.
- Test business rules directly in `TP.Domain.Test` without infrastructure or
  mocks. Cover orchestration and error mapping in the consuming projects.
- Use Moq for repository, blob, renderer, Azure SDK, and authentication service
  dependencies. Pass cross-project models and exceptions as test inputs.
- Test request validation, safe HTTP failures, cancellation, and caller scope
  through observable contracts.
- Keep unit tests independent of the Functions host, native rendering, Azure,
  Azurite, network, and credentials.
- Create common mocks and the subject under test in the test class constructor.
  Keep scenario-specific setups and assertions in the test method.
- Assert dependency calls only when the interaction is part of the contract.
- Use Arrange, Act, Assert and the [test naming convention](naming-conventions.md#test-names).
- Avoid private-method, incidental logging, and framework-internals assertions.

Tests do not prove hosted sign-in, consent, CORS, Linux compatibility, or arbitrary
AXAML isolation. Verify the environment separately using
[deployment checks](../../operations/deployment.md#verify-the-applications).
