# Method Design

Always apply these principles when writing, refactoring, or reviewing API
and UI code. They apply to both methods and standalone functions.

## Single Level of Abstraction Principle (SLAP)

Keep every statement in a method at the same level of detail. A high-level
method should describe the steps of an operation. Put the details of each
step in the method that performs it.

## Method and functional decomposition

Break a complex operation into small, clearly named methods. Give each
method one purpose and a clear result or effect. Extract a step when it
has a distinct purpose, even if it has only one caller. Reuse a method
when callers share the same behavior. Keep simple expressions inline when
they already match the surrounding level of detail.

## Stepdown Rule

Follow Robert C. Martin's Stepdown Rule from *Clean Code*. Organize classes
and modules so readers can follow the operation from top to bottom. Start
with the high-level method. Place the methods it calls directly below it,
in call order. Continue down to the implementation details. Place a shared
helper below the methods that use it.

For example, an asset resolver first extracts keys and then retrieves the
images. A reader should be able to follow those two steps before reaching
the XML traversal, attribute checks, or key parsing.
