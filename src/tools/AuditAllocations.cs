#!/usr/bin/env -S dotnet run --file
#:property TargetFramework=net11.0
#:property IsAotCompatible=false
#:property PublishAot=false
#:include Shared/ScriptProcess.cs

// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Scripts;

// Build once, measure all requested filters in one process, then explain the trace.
var toolRoot = ScriptProcess.Root();

if (args.Contains("--help"))
{
    Console.WriteLine(
        "dotnet run --file src/tools/AuditAllocations.cs -- [--root checkout] [--project name] [benchmark filters]\n"
            + "--project picks the benchmark project, such as HyperPresentation.Linux.Benchmarks.\nBENCHMARK_FRAMEWORK selects net11.0 (default) or net10.0.");
    return 0;
}

using var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var token = cancellation.Token;

var root = toolRoot;

var filters = new List<string>();

var projectName = "HyperPresentation.Benchmarks";

for (var index = 0; index < args.Length; index++)
{
    if (args[index] == "--root")
    {
        index++;
        if (index == args.Length)
        {
            throw new ArgumentException("--root requires a checkout path.");
        }

        root = Path.GetFullPath(args[index]);
    }
    else if (args[index] == "--project")
    {
        index++;
        if (index == args.Length)
        {
            throw new ArgumentException("--project requires a benchmark project name.");
        }

        projectName = args[index];
    }
    else if (args[index] != "--filter")
    {
        filters.Add(args[index]);
    }
}

var framework = Environment.GetEnvironmentVariable("BENCHMARK_FRAMEWORK") ?? "net11.0";

if (framework is not ("net10.0" or "net11.0"))
{
    throw new ArgumentException("BENCHMARK_FRAMEWORK must be net10.0 or net11.0.");
}

var project = Path.Combine(root, "src", "benchmarks", projectName);

var output = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
    ".cache",
    "hyperpresentation",
    "allocation-audits",
    Guid.NewGuid().ToString("N"));

_ = Directory.CreateDirectory(output);

Console.WriteLine($"Allocation evidence: {output}");

var build = await ScriptProcess.RunAsync(
    ScriptProcess.Dotnet,
    [
        "build",
        Path.Combine(project, $"{projectName}.csproj"),
        "-c",
        "Release",
        "-f",
        framework,
        "-m:1",
        "/nr:false",
        "/p:UseSharedCompilation=false",
        "-v",
        "q",
        "-clp:ErrorsOnly",
        "--nologo"],
    root,
    token);

if (build != 0)
{
    return build;
}

if (filters.Count == 0)
{
    filters.Add("*");
}

// A short BenchmarkDotNet run: the benchmarks trace allocations from start-up into the results folder, and one
// launch, warm-up and iteration is enough because allocations do not vary between runs.
var benchmarks = await ScriptProcess.RunAsync(
    ScriptProcess.Dotnet,
    [
        Path.Combine(project, "bin", "Release", framework, $"{projectName}.dll"),
        "--filter",
        ..filters,
        "--artifacts",
        output,
        "--launchCount",
        "1",
        "--iterationTime",
        "1000",
        "--iterationCount",
        "1",
        "--warmupCount",
        "1"],
    root,
    token);

if (Directory.GetFiles(output, "*.nettrace").Length == 0)
{
    Console.Error.WriteLine("No benchmark produced an allocation trace; nothing was measured.");
    return 1;
}

var audit = await ScriptProcess.RunAsync(
    ScriptProcess.Dotnet,
    [
        "run",
        "--file",
        Path.Combine(toolRoot, "src", "tools", "AllocationAudit.cs"),
        "--",
        output,
        Path.Combine(root, "src", "benchmarks", "allocations-explained.json")],
    root,
    token);

return benchmarks == 0 ? audit : benchmarks;
