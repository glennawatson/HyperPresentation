# Repository tools

Run tools from the checkout with `dotnet run --file src/tools/<name>.cs -- <arguments>`.
Each entry point targets .NET 11. `ScriptProcess.cs`, `SourceLines.cs` and `NativeMethods.cs` are shared source, not entry points.

| Task | Tool |
| --- | --- |
| Measure and explain allocations for all supplied benchmark filters in one process | `AuditAllocations.cs '*Benchmark*' '*Another*'` (`--root <checkout>` audits another worktree) |
| Compare a baseline ref with the current code using the same benchmark definitions | `CompareBenchmarks.cs <ref> '*Benchmark*' [more filters] [--leeway percent]` |
| Read existing allocation or CPU traces | `AllocationAudit.cs`, `CpuAudit.cs` |
| Name the source line behind each allocation or CPU sample | Set `HYPERPRESENTATION_SYMBOLS` to the folder of the built benchmark assemblies, which embed their PDB files, before `AuditAllocations.cs` or `AllocationAudit.cs` to see `File.cs:line` after each site. For CPU, run the benchmark project with `--cpu-lines --artifacts <folder>`, then `CpuAudit.cs <folder>` lists the busiest lines. |
| Recompile the Direct3D shaders after changing their HLSL, on Windows | `CompileDirect3DShaders.cs src/HyperPresentation.Rendering.Direct3D/Direct3DShaderCode.cs` |

Allocation and comparison evidence stays under `~/.cache/hyperpresentation`. Set `BENCHMARK_FRAMEWORK=net10.0` to measure the other supported runtime. The default is `net11.0`.
