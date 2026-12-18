// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Attributes;
using HyperPresentation.App.State;

namespace HyperPresentation.Benchmarks;

/// <summary>Measures reading and writing an app's saved state, which an app does as it opens, as a window closes and as files are opened.</summary>
public class AppStateBenchmarks
{
    /// <summary>The most recent files kept.</summary>
    private const int RecentLimit = 10;

    /// <summary>The place in the list of the file taken off it.</summary>
    private const int MiddleFile = 5;

    /// <summary>The recent files before each change.</summary>
    private static readonly string[] Recent =
    [
        "/home/a/one.pdf",
        "/home/a/two.pdf",
        "/home/a/three.pdf",
        "/home/a/four.pdf",
        "/home/a/five.pdf",
        "/home/a/six.pdf",
        "/home/a/seven.pdf",
        "/home/a/eight.pdf",
        "/home/a/nine.pdf",
        "/home/a/ten.pdf",
    ];

    /// <summary>The placement saved.</summary>
    private readonly WindowPlacement _placement = new(1280, 720, false);

    /// <summary>The folder the state files are in.</summary>
    private string _folder = string.Empty;

    /// <summary>A file that holds a placement.</summary>
    private string _saved = string.Empty;

    /// <summary>A file that is not there.</summary>
    private string _missing = string.Empty;

    /// <summary>A file that is written again and again.</summary>
    private string _written = string.Empty;

    /// <summary>Makes the folder and the file that holds a placement.</summary>
    /// <returns>A task representing the asynchronous setup.</returns>
    [GlobalSetup]
    public async Task Setup()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"hyperpresentation-state-{Path.GetRandomFileName()}");
        _saved = Path.Combine(_folder, "saved.json");
        _missing = Path.Combine(_folder, "missing.json");
        _written = Path.Combine(_folder, "written.json");
        await AppStateFile.WriteAsync(_saved, _placement, AppStateJson.Default.WindowPlacement, CancellationToken.None);
    }

    /// <summary>Removes the folder.</summary>
    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(_folder, true);

    /// <summary>The app opens and finds the placement it saved.</summary>
    /// <returns>The placement.</returns>
    [Benchmark]
    public Task<WindowPlacement?> ReadSaved() => AppStateFile.ReadAsync(_saved, AppStateJson.Default.WindowPlacement, CancellationToken.None);

    /// <summary>The app opens for the first time and finds no state.</summary>
    /// <returns>Nothing.</returns>
    [Benchmark]
    public Task<WindowPlacement?> ReadMissing() => AppStateFile.ReadAsync(_missing, AppStateJson.Default.WindowPlacement, CancellationToken.None);

    /// <summary>A window closes and its placement is saved in one step.</summary>
    /// <returns>A task that ends when the file holds the placement.</returns>
    [Benchmark]
    public Task Write() => AppStateFile.WriteAsync(_written, _placement, AppStateJson.Default.WindowPlacement, CancellationToken.None);

    /// <summary>A file already in the list is opened again and moves to the front.</summary>
    /// <returns>The new list.</returns>
    [Benchmark]
    public string[] AddKnownFile() => RecentFiles.Add(Recent, Recent[^1], RecentLimit, StringComparison.Ordinal);

    /// <summary>A file not in the list is opened and the oldest leaves the list.</summary>
    /// <returns>The new list.</returns>
    [Benchmark]
    public string[] AddNewFile() => RecentFiles.Add(Recent, "/home/a/eleven.pdf", RecentLimit, StringComparison.Ordinal);

    /// <summary>A file that is gone is taken off the list.</summary>
    /// <returns>The new list.</returns>
    [Benchmark]
    public string[] RemoveFile() => RecentFiles.Remove(Recent, Recent[MiddleFile], StringComparison.Ordinal);
}
