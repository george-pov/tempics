# UI Naming

- Use kebab-case filenames, one primary concept per file, and colocated
  `.spec.ts` files. Group files by owner and match page folders to routes where
  practical.
- Use app-prefixed kebab-case selectors. Use PascalCase for types and camelCase
  for functions and members.
- Name by role or behavior. Avoid catch-all names and default component,
  service, model, interface, or type suffixes. Use Request and Response for
  transport types and State or Store for state and its owner.
- Default to at most 24 characters. Use 25 to 28 only when clearer. The limit
  for repo-owned names is 28 characters. Preserve required external spelling.
- Use affirmative boolean names. Mark stable members readonly and template-only
  members protected. Keep renames tied to functional work.
