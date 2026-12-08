# UI Development Standards

Use the Angular style guide as the baseline and follow these repository conventions.

- Use strict TypeScript, standalone OnPush components, and lazy routes. Prefer
  functional Angular APIs, typed forms, and declarative templates. Use explicit
  types at boundaries and narrow unknown values.
- Colocate templates, styles, and tests. Keep workflows and state with their
  pages. Extract reusable logic with a clear owner.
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
  third-party types. Use
  [Component Lab](component-lab.md) for shared control examples.

See [naming](naming-conventions.md), [styling](styling.md), and [testing](testing.md).
