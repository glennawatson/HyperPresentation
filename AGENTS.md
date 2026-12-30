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
- Use a source generator, not a base class, when many types need the same members. Elements list `IGenerated` beside `IPanel`, `IHorizontal` or `IRowView` for their shape. Layout support comes from the types and their names, never from custom attributes.

### Observables

- Give each event and changing value an observable of its own with its own type, declared `public partial IObservable<T> Name { get; }`.
  The source generator writes the signal. Never make one stream that callers must switch on.
- Use ReactiveUI.Primitives as it is, and its `Advanced` classes over the extension methods. Write no signals, schedulers or timers
  of our own. Move work between threads with a sequencer, such as `WindowSynchronizationContext.Sequencer`.

### No static state

- Never keep state in a `static` field or property: no singletons, no global loggers, no caches, no ambient settings.
- Constants, `static readonly` tables that never change, and pure `static` methods are fine.
- Pass state explicitly: as an argument, in a state record, or in an options record the caller builds.

### Logging

- Log only through `Microsoft.Extensions.Logging`: take an `ILogger` and write with `[LoggerMessage]` methods.
- Never create a `LoggerFactory` in library code. The app gives the library its `ILogger` through options or state,
  and code with no logger given uses `NullLogger.Instance`.

### Native calls

- Call native libraries with `LibraryImport` in a `NativeMethods` class. Take `Span<T>`, `ReadOnlySpan<T>`, `ref`, `in` and `out`
  in the signature, and `SafeHandle` for a handle the code owns. Use a raw pointer only where a native structure holds an
  address inside it, and keep the pointer inside one small method.
- Objective-C calls (Metal and Cocoa) go through `objc_msgSend` imports cast to the exact signature of the method, never
  variadic, with `nint` handles and `nuint` for `NSUInteger`. A structure larger than 16 bytes is passed by value. A Mac
  is Apple silicon, so a returned structure also comes back through `objc_msgSend`. Whoever keeps an autoreleased object past its pool sends `retain` and
  later `release` exactly once; a Core Foundation `Create` result is released once and a failed create (0) never. A frame
  allocates nothing, so a per-frame owner is a stack scope over a `stackalloc` span, not a `SafeHandle`. Logic that needs no
  Mac sits in plain files that the `Windowing.MacOS.Tests` project compiles with `Compile Include`.
- Every project targets plain `net10.0` and `net11.0`, never a platform framework such as `net11.0-macos`. Take no macOS
  workload, Xamarin, macios or MAUI dependency. The macOS tests reach AppKit through the types in `src/tests/Shared/Cocoa`.
  macOS means 26 or later on Apple silicon; the Mac project refuses anything else.
- The platform project an app head references decides the platform: each declares `HyperPresentation.Platform.PlatformHost`
  with the same members. Add no registration or selection layer, and no operating system check in shared projects.
- A single-system project is marked with `[assembly: SupportedOSPlatform]`, and so is each head, test and benchmark that
  references it. It makes no runtime operating system check. The macOS window keeps one processor check, because a platform
  annotation cannot say arm64.
- The Vulkan backend is the one exception. The Vulkan loader has a different file name on each system, and the Vulkan
  specification says to find every instance and device function with `vkGetInstanceProcAddr` and `vkGetDeviceProcAddr`.
  A `LibraryImport` cannot do either. `HyperPresentation.Rendering.Vulkan` loads the loader with `NativeLibrary` and calls
  functions through `delegate* unmanaged` pointers found by name, in `NativeMethods` (instance and global functions) and
  `VulkanDeviceCalls` (device functions). Dispatchable handles are `nint`; the other handles are `ulong`.
- Xlib gives its error handler no context. The handler keeps what it needs in Xlib's own per-display extension data and
  process-wide context table, never in a static field.

### Public API

- Do not hide what external users could use. Make types and members public unless they expose a half-built state
  or an implementation detail that would lock the design.
- Do not use `internal` members on public interfaces to stop others implementing them.
- Make everything public as far as is reasonable; never use `internal` as the default, and say in one line why when you do.

### Duplication

- Do not copy code. Move shared logic into a static helper with a record for its state, in product and test code alike.
- Share test helpers between test projects from `src/tests/Shared` with `<Compile Include>`.

### JavaScript

- Hold every script to the C# standard in JavaScript's own style: a `/** ... */` comment on every function and module value,
  `@param` and `@returns` for each parameter and result, a named module constant for every number but 0 and 1, `const` or `let`
  and never `var`, and lines of 200 characters at most. `ScriptStyleTests` finds every script in the source tree and enforces it.
- Keep one module per concern, embedded in its assembly and imported from memory, so a page fetches no script.

### Tests

- Tests and benchmarks of one system sit in that system's project: `*.Linux.Tests`, `*.Windows.Tests`, `*.MacOS.Tests` and
  `*.Linux.Benchmarks`, `*.Windows.Benchmarks`. Shared projects hold no operating system check or system skip; share a
  source file with `<Compile Include>` when each system runs it. Each system's test project has a `RunOnSystem.cs` with
  `[assembly: RunOn(OS.…)]`, so its tests run on that system and skip elsewhere. No MSBuild test gating.
- Keep line and branch coverage at 100% for the libraries. Expose hard-to-reach logic as `internal static` methods with
  their own tests.
- Use `[ExcludeFromCodeCoverage]` only on the smallest method that platform or threading limits make untestable, with a
  comment that says why, after moving every testable part into its own method.
- Give public API, and internal API where able, CsCheck fuzz tests. Where a fuzz test is not feasible, say why in the test file.
- The CI Linux runner has no Vulkan driver, so measure the Vulkan backend and the Linux windows on a machine with a GPU,
  outside any command sandbox. Without Xvfb, run the Windowing tests in a headless KWin session, which lets the X11 tests
  start a rootful Xwayland that shows on no desktop. Use `dotnet run --file src/tools/RunHeadlessTests.cs -- Windowing.Linux.Tests net11.0`
  (and `Windowing.Vulkan.Tests` and `Windowing.Vulkan.Linux.Tests` for the Vulkan backend). Run `*.Windows.Tests` on Windows
  or with `dotnet run --file src/tools/RunWineTests.cs -- Windowing.Windows.Tests`.
  It starts the KWin under `dbus-run-session`: a KWin on the desktop's session bus registers its shortcuts with the
  desktop's KWin and disables them all (Alt+Tab included) when it exits, so never start one by hand.
