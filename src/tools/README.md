# Repository tools

Run tools from the checkout with `dotnet run --file src/tools/<name>.cs -- <arguments>`.
Each program sits directly in `src/tools` and targets .NET 11. Source shared between programs lives in `src/tools/Shared` and is pulled in with `#:include Shared/<name>.cs`, so building a program checks the shared files too.

| Task | Tool |
| --- | --- |
| Measure and explain allocations for all supplied benchmark filters in one process | `AuditAllocations.cs '*Benchmark*' '*Another*'` (`--root <checkout>` audits another worktree) |
| Compare a baseline ref with the current code using the same benchmark definitions | `CompareBenchmarks.cs <ref> '*Benchmark*' [more filters] [--leeway percent]` |
| Read existing allocation or CPU traces | `AllocationAudit.cs`, `CpuAudit.cs` |
| Name the source line behind each allocation or CPU sample | Set `HYPERPRESENTATION_SYMBOLS` to the folder of the built benchmark assemblies, which embed their PDB files, before `AuditAllocations.cs` or `AllocationAudit.cs` to see `File.cs:line` after each site. For CPU, run the benchmark project with `--cpu-lines --artifacts <folder>`, then `CpuAudit.cs <folder>` lists the busiest lines. |
| Run a test project in a headless KWin session that shows on no desktop and leaves the desktop's shortcuts alone | `RunHeadlessTests.cs Windowing.Tests net11.0 [test runner arguments]` |
| Hear an app with Orca in a headless KWin session with its own accessibility bus and settings, and keep the speech in a log, without touching the desktop's screen reader | `RunOrcaSession.cs <log folder> <app.dll> [app arguments]`. It needs `orca`, `at-spi2-core` and KWin installed; Orca's debug log, with every line it speaks, is `orca.log` in the log folder. |
| Run a test project's Windows build under Wine, with Direct3D 11 on DXVK and Direct3D 12 on vkd3d-proton, on the GPU, in a headless KWin session and a private prefix under `~/.cache/hyperpresentation/wine` | `RunWineTests.cs Windowing.Tests [test runner arguments]`. It publishes a win-x64 self-contained net11.0 build (set `HYPERPRESENTATION_WINE_FRAMEWORK=net10.0` for the other), makes the prefix on first use (the first run downloads vkd3d-proton), and starts its own X server, so no window shows on the desktop. Pick the GPU with `MESA_VK_DEVICE_SELECT`. `RunWineTests.cs Benchmarks --filter '*IconFirstDraw*' --inProcess --no-trace` runs benchmarks the same way. |
| Recompile the Direct3D shaders after changing their HLSL, on Windows | `CompileDirect3DShaders.cs src/HyperPresentation.Rendering.Direct3D/Direct3DShaderCode.cs` |

### Choosing the Wine build

`RunWineTests.cs` picks the Wine build in this order: `HYPERPRESENTATION_WINE`; the newest `GE-Proton*` build under `~/.cache/hyperpresentation/proton-ge` and `~/.local/share/Steam/compatibilitytools.d` (ProtonPlus's "Proton-GE Latest" folder counts, named by its `version` file); then the system's `wine`. Set `HYPERPRESENTATION_WINE=wine` to force the system's build. The run starts by printing the Wine build it uses. Set the variable to a wine program, or to the folder of a Wine or Proton build (for example an unpacked Proton-GE release from <https://github.com/GloriousEggroll/proton-ge-custom/releases>; check the `.sha512sum` file published beside the download). The tool looks for `files/bin/wine`, `dist/bin/wine`, `bin/wine` and `wine` in that folder, and needs `wineserver` beside the program it finds.

```console
HYPERPRESENTATION_WINE=/path/to/GE-Proton-folder dotnet run --file src/tools/RunWineTests.cs -- Windowing.Tests
```

Each checkout has its own prefix, so one run never ends another checkout's Wine server; do not start two runs from one checkout at once. A chosen build's prefix is `~/.cache/hyperpresentation/wine/prefix-<hash of the wine path>-<hash of the checkout>`, so builds never share one. When the build has Proton's `lib/wine/dxvk` and `lib/wine/vkd3d-proton` folders, the tool copies those DLLs into the prefix and forces them native, as Proton's launcher does. Any other chosen build gets vkd3d-proton from `winetricks`, like the system's.

A process under Wine has about a thousand Direct3D 12 device starts in it, and then it stops with no test summary. Wine's `dlls/win32u/vulkan.c` ignores a failed `pthread_key_create`, and some Vulkan drivers take a thread key for each instance and never delete it. The rendering libraries keep a DXGI factory for the life of the process, so the drivers are loaded once. A test that makes hundreds of Direct3D 12 devices keeps one device alive with `Direct3D12Hold`, so that they share it.

Allocation and comparison evidence stays under `~/.cache/hyperpresentation`. Set `BENCHMARK_FRAMEWORK=net10.0` to measure the other supported runtime. The default is `net11.0`.
