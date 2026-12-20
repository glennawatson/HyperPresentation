// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using TUnit.Core.Interfaces;

namespace HyperPresentation.Icons.Tests;

/// <summary>
/// The Linux end point's packages as the release makes them, packed into a folder of their own with a version no other build has, so a
/// project can reference them by <c>PackageReference</c> alone. It is made once for a test run, and what it put in the packages cache goes with it.
/// </summary>
[DebuggerDisplay("PackedFeed: {Version}")]
public sealed class PackedFeed : IAsyncInitializer, IAsyncDisposable
{
    /// <summary>The projects whose packages the Linux end point needs, the end point first, and the app library beside them.</summary>
    private static readonly string[] Projects =
    [
        "Platform.Linux", "Icons.Baking", "Icons", "Controls", "Windowing", "Core", "Text", "Rendering.Cpu", "Rendering.Vulkan",
        "Platform.Media", "App",
    ];

    /// <summary>The names of folders, at any depth, that are not copied: build output, tests and what a pack does not read.</summary>
    private static readonly HashSet<string> Skipped =
    [
        with(StringComparer.OrdinalIgnoreCase),
        "bin", "obj", ".git", ".claude", "TestResults", "BenchmarkDotNet.Artifacts", "tests", "benchmarks", "examples", "docs", "tools",
    ];

    /// <summary>The folder of the copy of the source the packages are built in.</summary>
    private string _copy = string.Empty;

    /// <summary>Gets the folder the packages are in.</summary>
    public string Folder { get; private set; } = string.Empty;

    /// <summary>Gets the version the packages have.</summary>
    public string Version { get; private set; } = string.Empty;

    /// <inheritdoc/>
    public async Task InitializeAsync()
    {
        Version = $"0.0.1-test.{Guid.NewGuid():N}";
        Folder = Directory.CreateTempSubdirectory("hpfeed-").FullName;

        // The packing builds in a copy of the source of its own. The test run's build, its loaded compiler and the other test projects
        // that CI runs beside this one all use the repository's build folders, and a build of a new version cannot overwrite a file
        // another process holds open.
        _copy = RealPath(Directory.CreateTempSubdirectory("hpsrc-").FullName);
        var source = FindSource();
        CopyTree(Path.GetDirectoryName(source)!, _copy);
        var copiedSource = Path.Combine(_copy, Path.GetFileName(source));
        foreach (var project in Projects)
        {
            var csproj = Path.Combine(copiedSource, $"HyperPresentation.{project}", $"HyperPresentation.{project}.csproj");
            var arguments = new[] { "pack", csproj, "-c", "Release", "-v", "q", "--nologo", "-o", Folder, $"-p:MinVerVersionOverride={Version}" };
            var result = await DotNetCommand.RunAsync(copiedSource, arguments, CancellationToken.None).ConfigureAwait(false);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Packing {project} failed:{Environment.NewLine}{result.Output}");
            }
        }
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync()
    {
        if (Folder.Length > 0)
        {
            Directory.Delete(Folder, recursive: true);
        }

        if (_copy.Length > 0)
        {
            Directory.Delete(_copy, recursive: true);
        }

        var cache = Environment.GetEnvironmentVariable("NUGET_PACKAGES") is { Length: > 0 } custom
            ? custom
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
        foreach (var package in Directory.GetDirectories(cache, "hyperpresentation.*"))
        {
            var installed = Path.Combine(package, Version);
            if (Directory.Exists(installed))
            {
                Directory.Delete(installed, recursive: true);
            }
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Follows every link in a folder's path. The compiler reads the real path of a source file, and it finds the .editorconfig above it
    /// by that path, so a copy made under a linked folder (macOS keeps its temporary files under /var, a link to /private/var) would
    /// not find the repository's settings.
    /// </summary>
    /// <param name="path">The full path of a folder that exists.</param>
    /// <returns>The path with no link in it.</returns>
    private static string RealPath(string path)
    {
        var resolved = Path.GetPathRoot(path) ?? string.Empty;
        foreach (var part in path[resolved.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            resolved = Path.Combine(resolved, part);
            if (new DirectoryInfo(resolved).ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                resolved = target.FullName;
            }
        }

        return resolved;
    }

    /// <summary>Copies a folder and what is under it, except the folders that are not needed to pack.</summary>
    /// <param name="from">The folder to copy.</param>
    /// <param name="to">The folder to copy into, which exists.</param>
    private static void CopyTree(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from))
        {
            File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
        }

        foreach (var folder in Directory.GetDirectories(from))
        {
            var name = Path.GetFileName(folder);
            if (Skipped.Contains(name))
            {
                continue;
            }

            var target = Directory.CreateDirectory(Path.Combine(to, name)).FullName;
            CopyTree(folder, target);
        }
    }

    /// <summary>Finds the folder of the source, which holds the solution.</summary>
    /// <returns>The folder.</returns>
    /// <exception cref="DirectoryNotFoundException">The solution is not in a folder above the tests.</exception>
    private static string FindSource()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "HyperPresentation.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("The source folder with HyperPresentation.slnx is not above the tests.");
    }
}
