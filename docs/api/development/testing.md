# API Testing

The test projects live under `src/api/Tests/`. Each directly references its
production project and uses `<ProductionType>Tests` for the unit test class and
filename.
Use the [command guide](build-and-test.md) to run them.

| Test project | Production project |
| --- | --- |
| `TP.Application.Test` | `TP.Application` |
| `TP.BlobStorage.Test` | `TP.BlobStorage` |
| `TP.TableStorage.Test` | `TP.TableStorage` |
| `TP.AzureFunctions.Test` | `TP.AzureFunctions` |

Apply the shared [testing principles](../../development/testing.md).

- Exercise production behavior within the test project's own source project.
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
