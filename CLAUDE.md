# Project rules

HyperPresentation is a toolkit-free UI layer for .NET on Linux, Windows and macOS: native windows, GPU and CPU render backends, input and screen reader access. Its first user is HyperPDF, whose primary users are people with ADHD or autism, so keep controls clear, stable and adjustable, and improve low-vision access alongside.

- **Frozen collections are banned.** Use `Dictionary` or `HashSet`. The global long-running-application exception does not apply.
- **No UI toolkit and no XAML.** HyperPresentation owns its windows and render backends per platform. Never add Avalonia, MAUI, GTK, Qt or a wrapper library.
- **Nothing app-specific.** No PDF, document or viewer types. An app passes its own names, settings and content in.

## Working under a goal

- When a `/goal` is active, keep working until the goal is met. Never stop, pause or end a turn to wait for CI, a push, a build or a monitor. Start the next piece of goal work straight away and read CI results whenever they arrive.
- A running or pending CI job is not a reason to report back. Fix a failure when it shows up; otherwise carry on with the remaining goal items.
- Report back only when the whole goal is done, or when a decision is genuinely blocked on the user.

## Performance

- Low allocations and low execution time are core requirements. Back every change with BenchmarkDotNet, baseline against change under the same conditions. Overlapping error bars are inconclusive. Every feature needs a benchmark.
- Measure allocations with EventPipe and `src/tools/AllocationAudit.cs`, never `MemoryDiagnoser`. Remove every measured allocation; explain one in `src/benchmarks/allocations-explained.json` only when removing it is exhausted or costs a dramatic time penalty. The render and frame hot paths must not allocate.
- Look for fast paths first (early exits, caches, skipping unchanged work), then SIMD and the GPU.
- Run benchmarks and audits as one set: pass every filter to one invocation.

## Implementation

- Behaviour lives in focused static classes with helpers over records that hold the state. `partial` is only for source generators. Callers compose helpers directly; no facades.
- Static fields only for state that never changes after initialisation. Mutable reusable state belongs to the caller's lifetime owner and is passed explicitly.
- Sealed positional records for snapshots, positional readonly record structs for small values, classes for genuinely mutable state and owned lifetimes.
- Never use value tuples, including swaps. Name the shape with a positional record. Deconstruction of records is fine.
- Every project targets `net10.0;net11.0`. Versions live in `Directory.Packages.props`.
- Shipped code is trim and Native AOT safe: no reflection.
- Use ReactiveUI.Primitives observables, `SubscribeSafe`, `MultipleDisposable` and `static` lambdas; never `+=`; never block on async.
- Hot paths are byte-first and span-based: pooled buffers, measured SIMD, early exits. Shared caches are thread-safe.
- Use the newest .NET 11 APIs. Keep each `#if NET11_0_OR_GREATER` in a small helper in the project's `Compat/` folder with the .NET 10 fallback behind the same signature.
- C# 15 is on. Use unions only for reference-type cases.
- Analyzers: only 0, 1 and -1 inline (hex tables are fine); complexity 10, cognitive 15; no `x++` inside an expression; members of internal types are internal; overloads, not optional parameters; braced switch sections. Fix warnings, never suppress.
- Native code: P/Invokes use `LibraryImport` and live in a `NativeMethods` class per library. The platform layers and render backends bind the operating system directly (X11, Wayland, Win32, Cocoa, Vulkan, Direct3D, Metal, AT-SPI over D-Bus, UI Automation). Ask the owner before adding any other native library.
- No `InternalsVisibleTo` to a production assembly. Share source between projects with an explicit `Compile Include`, as `HyperPresentation.Rendering.Direct3D12` does for the Direct3D shader bytecode.

## Layout

- `src/HyperPresentation.Core` — primitives every layer shares: the accessibility tree, BGRA render surfaces, layout rectangles, keyboard and pointer vocabulary, native library loading.
- `src/HyperPresentation.Windowing` — contracts shared by every platform: `IPlatformWindow`, `IRenderBackend`, `IFramePass`, `IAccessibilityBridge`, `AccessibleWindow`.
- `src/HyperPresentation.Rendering.Cpu`, `.Vulkan`, `.Direct3D`, `.Direct3D12`, `.Metal` — render backends. GPU is the default; CPU is the fallback.
- `src/HyperPresentation.Platform.Linux` (Wayland, X11, AT-SPI), `src/HyperPresentation.Platform.Windows` (Win32, UI Automation), `src/HyperPresentation.Platform.MacOS` (Cocoa, NSAccessibility) — platform windows and accessibility bridges. `LinuxPlatform.Open`, `WindowsPlatform.Open` and `MacOSPlatform.Open` give an app its window.
- Tests are in `src/tests`, benchmarks in `src/benchmarks`, single-file tools in `src/tools`.

## Verification

Always pass `-v q --nologo` (and `--no-restore` after the first build). Filter tests to the class or method being worked on until final verification. Warnings are failures. With SDK 11, use absolute paths for `--project`; runner arguments follow `--`.

```console
dotnet build src/HyperPresentation.slnx -v q --nologo
dotnet test --project "$PWD/src/tests/HyperPresentation.Windowing.Tests/HyperPresentation.Windowing.Tests.csproj" -f net11.0 -v q --nologo --no-restore -- --treenode-filter '/*/*/ClassName/*'
dotnet run -c Release -f net11.0 --project src/benchmarks/HyperPresentation.Benchmarks -- --filter '*Relevant*'
dotnet run --file src/tools/AuditAllocations.cs -- '*Relevant*'
```

Windows-only tests (Win32, UI Automation, Direct3D) run on the local Windows VM with `winvm test` from the repository root. There is no local macOS machine: the Cocoa and Metal code is built and tested only by CI, which runs with `includeMacOS: true`.

Until HyperPresentation is published, pack it into the sibling `nuget` folder that HyperPDF's `nuget.config` reads: `dotnet pack src/HyperPresentation.slnx -c Release -o ../nuget -v q --nologo`. A repack of the same version needs the `hyperpresentation.*` folders removed from the NuGet package cache before HyperPDF restores it.

Keep `README.md` for people using the packages. Add no attribution trailers. Follow the user's current commit and publishing instructions.
