# AGENTS.md

Root instructions for agents working in the Tempics repository.

## Purpose

This file is the root navigation and operating policy for agents. It contains
repository lineage, workflow rules, and task routing. It must not duplicate
durable architecture documents or individual feature records.

Use this hierarchy:

1. `AGENTS.md`: agent policy, repository context, and task routing.
2. `README.md`: concise human-facing table of contents for durable docs.
3. `docs/`: durable product, architecture, API, UI, development, and
   operations documentation.
4. `.work/`: optional local records and transient artifacts.

`docs/product.md` owns the future product target. Other durable docs describe
current behavior, supported procedures, and applicable engineering standards.
Keep future capability requirements in the product document and link to them.
Keep docs short: record stable boundaries, essential procedures, and contracts.
Link to source for changing implementation details; avoid repeated rules,
symbol-by-symbol walkthroughs, and exhaustive source/test inventories.

Do not reference `.work/` from `README.md` or durable documents under `docs/`.

## Read Order

Before changing code:

1. Read this file.
2. Read `docs/README.md` and the relevant durable documents.
3. Inspect the relevant source, project, and test files.
4. Check the worktree with `git status --short` and preserve unrelated changes.

For narrow documentation changes, read this file and the files being changed.
Existing `.work/` records may provide context when relevant.

## Task Routing

- Frontend changes: read `docs/architecture.md`, `docs/ui/architecture.md`,
  `docs/ui/development/development-guidelines.md`,
  `docs/ui/development/naming-conventions.md`, and the relevant testing or
  styling guidance, then inspect `src/ui/` and affected API contracts.
- API, rendering, persistence, authentication, or Azure changes: read
  `docs/architecture.md`, `docs/api/architecture.md`,
  `docs/api/development/development-guidelines.md`,
  `docs/api/development/naming-conventions.md`, and
  `docs/api/development/testing.md`, then inspect `src/api/` and all
  affected consumers.
- Reviews: compare source, tests, and durable docs against the user's
  requirements. Report findings in the response by default.

## Repository Context

Tempics is based on ideas and experience from
[Html2B](https://github.com/george-pov/html2b). It became a separate project
after establishing that Avalonia UI can render XAML-based visual templates,
expressed as AXAML, to PNG images.

Html2B is historical and technical reference material, not part of the Tempics
product story. Do not mention Html2B in `README.md`, durable product docs, or
user-facing product copy.

Use `docs/product.md` for target ownership requirements and `docs/architecture.md`
for implemented boundaries.

## Repository Boundaries

- `src/ui/`: Angular 22 frontend workspace.
- `src/api/`: Azure Functions v4 API using the .NET 10 isolated worker.
- `docs/`: tracked, durable human-facing documentation.
- `.work/`: ignored, local-only agent workflow and feature records.

Keep repository information in the correct location:

- Durable system behavior and architecture belong in `docs/`.
- Human-facing durable documentation navigation belongs in `README.md`.
- Agent workflow, implementation gaps, and transition notes belong in
  `AGENTS.md` or `.work/`.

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

## Product And Operations Routing

- Read `docs/product.md` for target capabilities and unresolved product choices.
- Read `docs/architecture.md` for the current system.
- Start operational work at `docs/operations/README.md` and follow the relevant
  setup, deployment, or hosting guide.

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
- Verify behavior from current source before describing it as implemented or
  tested.
- Keep `README.md` concise and focused on durable human-facing documentation
  navigation. Do not put repository history, agent instructions, implementation
  status, or transition language there.
- Update implementation, tests, and durable docs together when a contract
  changes.
- Treat frontend-backend request and response shapes as integration contracts.
- Use direct, concise language and standard ASCII characters in repository
  files.

## Validation

After implementation changes, run the smallest validation that covers the
changed surface. Report completed checks in the response. For skipped checks,
explain the reason, risk, and recovery path.

For documentation-only changes, read back changed files, verify links and paths,
search for stale names, and run `git diff --check`.
