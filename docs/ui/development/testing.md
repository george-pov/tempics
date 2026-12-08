# UI Testing

Apply the shared [testing principles](../../development/testing.md).
Run UI checks through the [workspace commands](build-and-test.md).

- Test accessible, observable behavior, including meaningful success, failure,
  and cancellation. Test pure logic without Angular where practical.
- Fake HTTP and authentication. Verify client requests and mappings alongside
  backend contract changes. Exercise one shell-to-client flow with mocked HTTP.
- Keep shared-control behavior in its own tests and verify the lab route. Use
  [Component Lab](component-lab.md) to check keyboard use, zoom, and layouts.
- Keep live verification separate from unit tests.
