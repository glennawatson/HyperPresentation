# HyperPresentation

- Keep the toolkit cross-platform and app-neutral. Do not add a UI toolkit, XAML, or app-specific types.
- Keep controls accessible and preserve keyboard and screen-reader behavior.
- Keep shipped code trim and Native AOT safe. Use the existing analyzers without suppressing warnings.
- Keep rendering and frame hot paths allocation-free. Use `Dictionary` or `HashSet`, not frozen collections.

## Strict design rules

These rules have no exceptions beyond the ones written here. Break one only with the owner's explicit approval for that case.

### No inheritance in our own code

- Never write an `abstract` class, a base class, or a class or record that derives from another of our own types.
- Never use `virtual`, `override`, `protected` or `private protected` in our own types. Every class is `sealed` or `static`.
- The only allowed derivation is one a dependency forces: `Attribute`, `Exception`, `JsonSerializerContext`,
  `DiagnosticAnalyzer`, `IIncrementalGenerator` and the like. Name the dependency in the type's documentation.
- Share behaviour with `static` helper classes. Keep shared state in `record`, `record struct` or `readonly record struct`
  types that the helpers take as arguments. Use interfaces for the shapes callers depend on.
- Pass a struct by value unless its size warrants otherwise. Let the analyzers decide: rules such as PSH1007 report a struct
  large enough that `in` costs less than the copy, so add `in` where they ask and nowhere else. A small struct, such as one of
  32 bits, always goes by value. Use `ref` only when the callee must change the caller's value.
- State that changes after it is made and is shared by reference, such as an element's settings, is a `sealed class`: the
  analyzers require record properties to be init-only (SST1802), and mutable struct state reached through `ref` properties
  sends the CA1508 data-flow analysis into a run that never ends.
- Use a `ref struct` for state that lives only for one operation, such as a cursor, a writer or one pass over a frame, so it
  stays on the stack and can hold `Span<T>` buffers. Fill such buffers with `stackalloc` behind a constant length check,
  falling back to `ArrayPool<T>` above it.
- Use a source generator, not a base class, when many types need the same members. Elements use `[GeneratedElement]`.

### No static state

- Never keep state in a `static` field or property: no singletons, no global loggers, no caches, no ambient settings.
- Constants, `static readonly` tables that never change, and pure `static` methods are fine.
- Pass state explicitly: as an argument, in a state record, or in an options record the caller builds.

### Logging

- Log only through `Microsoft.Extensions.Logging`: take an `ILogger` and write with `[LoggerMessage]` methods.
- Never create a `LoggerFactory` in library code. The app gives the library its `ILogger` through options or state,
  and code with no logger given uses `NullLogger.Instance`.

### Public API

- Do not hide what external users could use. Make types and members public unless they expose a half-built state
  or an implementation detail that would lock the design.
- Do not use `internal` members on public interfaces to stop others implementing them.

### Duplication

- Do not copy code. Move shared logic into a static helper with a record for its state, in product and test code alike.
- Share test helpers between test projects from `src/tests/Shared` with `<Compile Include>`.

### Tests

- Keep line and branch coverage at 100% for the libraries. Expose hard-to-reach logic as `internal static` methods with
  their own tests.
- Use `[ExcludeFromCodeCoverage]` only on the smallest method that platform or threading limits make untestable, with a
  comment that says why, after moving every testable part into its own method.
- Give public API, and internal API where able, CsCheck fuzz tests. Where a fuzz test is not feasible, say why in the test file.
- The CI Linux runner has no Vulkan driver, so measure the Vulkan backend and the Linux windows on a machine with a GPU,
  outside any command sandbox. Without Xvfb, run the Windowing tests in a headless KWin session, which lets the X11 tests
  start a rootful Xwayland that shows on no desktop:
  `kwin_wayland --virtual --socket hp-tests --exit-with-session "sh -c 'HYPERPRESENTATION_HEADLESS_WAYLAND=1 exec dotnet test --project tests/HyperPresentation.Windowing.Tests'"`
