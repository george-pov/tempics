# AGENTS.md

Root policy and task routing for agents working in Tempics.

## Documentation

- Code is the source of truth for implemented behavior. Check the relevant
  source, tests, configuration and automation. Leave API request and response
  shapes, validation rules, limits and error mappings in code and tests.
- Keep `README.md` a short entry point and `docs/README.md` the task index.
  Keep guides flat unless several related documents need their own directory.
- Document decisions and their rationale, ownership boundaries, engineering
  standards and essential integration or operational knowledge that is hard
  to infer from code. Keep product intent and open choices in `docs/product.md`.
- Give each rule one home. Link to it instead of repeating it. Omit source
  inventories and implementation walkthroughs. Include file paths only when
  needed for a procedure. Internal refactors alone require no doc changes.
- Keep agent workflow, implementation gaps and transition notes in this file
  or in optional local records under `.work/`. Keep repository history and
  implementation status out of the README. Do not reference `.work/` from
  `README.md` or `docs/`.

## Read Order

Before changing code, follow this order.

1. Read this file.
2. Read `docs/README.md` and the relevant durable documents.
3. Inspect the relevant source, project, and test files.
4. Check the worktree with `git status --short` and preserve unrelated changes.

For narrow documentation changes, read this file and the files being changed.
Existing `.work/` records may provide context when relevant.

## Task Routing

- For code changes, read `docs/architecture.md` and the
  [shared standards](docs/development.md#shared-standards).
  - For Angular changes, read [UI development](docs/development.md#ui-development).
    Inspect `src/ui/` and affected API contracts.
  - For API, rendering, persistence, authentication or Azure changes, read
    [API development](docs/development.md#api-development). Inspect `src/api/`
    and affected consumers.
- For configuration and local setup, read `docs/setup.md`. For hosted
  operations, read `docs/operations.md`.
- For product decisions, read `docs/product.md` and `docs/architecture.md`.
- For reviews, compare source, tests, and durable docs against the user's
  requirements. Report findings in the response by default.

## Scope And Authorization

- When the user requests implementation, proceed directly. No feature plan,
  task list, or separate execution approval is required.
- Create or update records in `.work/features/` only when the user explicitly
  requests them. A plan and a task list can each be requested independently.
- For planning, clarification, or review alone, use read-only inspection and
  limit edits to any documents the user explicitly requests.
- Obtain separate authorization for deployment, live Azure changes,
  destructive actions, and Git operations that change state, including
  commits, pushes, and pull requests.

## Security Boundaries

- Validate upload type, size, dimensions, and ownership.
- Enforce per-user authorization on every template, asset, and generated-image
  operation.
- Keep credentials, tokens, connection strings, and user data out of source
  control, logs, documentation, and generated artifacts.

## Core Agent Rules

- Preserve user changes and do not revert unrelated modified files.
- Prefer small end-to-end slices that keep the solution buildable.
- Start with the simplest implementation that meets the current requirements
  and contracts. Reuse existing patterns and keep state with the feature that
  owns it.
- Add abstractions, extra state, defensive checks, and recovery flows only for
  a current requirement or a demonstrated failure. Defer optional features and
  refinements until needed. Keep required security, accessibility, and data
  safety intact.
- Keep simplification within documented architecture, ownership boundaries,
  and integration contracts. If a simpler approach changes a foundational
  design decision, record and review it before implementation. Do not let code
  silently drift from the agreed design.
- Do not perform broad rewrites unless the user explicitly asks for them.
- Treat frontend-backend request and response shapes as integration contracts.
  Update affected producers, consumers and tests together. Update the owning
  guide in the same change if a documented decision, contract or procedure changes.
- Use direct, concise language and standard ASCII characters in repository
  files.

## Validation

After implementation changes, run the smallest validation that covers the
changed surface. Report completed checks in the response. For skipped checks,
explain the reason, risk, and recovery path.

For documentation-only changes, read back changed files, verify links and paths,
search for stale names, and run `git diff --check`.
