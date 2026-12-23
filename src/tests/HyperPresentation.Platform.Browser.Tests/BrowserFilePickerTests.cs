// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that files picked in the browser's chooser are copied where the app can open them, and that the chooser offers the kinds asked for.</summary>
public sealed class BrowserFilePickerTests
{
    /// <summary>The name two of the picked files share.</summary>
    private const string Twice = "a.txt";

    /// <summary>The longest a pick is given to finish.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    /// <summary>The kinds of file a text editor opens.</summary>
    private static readonly FileFilter[] TextKinds = [new("Text", ["*.txt", "*.md"]), new("Notes", ["*.md", "*.note"])];

    /// <summary>Verifies that the kinds of file become the browser's list of endings, once each, and that a kind for any file offers every file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AcceptOf_ListsEachEndingOnce()
    {
        await Assert.That(BrowserFilePicker.AcceptOf(TextKinds)).IsEqualTo(".txt,.md,.note");
        await Assert.That(BrowserFilePicker.AcceptOf([])).IsEqualTo(string.Empty);
        await Assert.That(BrowserFilePicker.AcceptOf([.. TextKinds, new("All", ["*"])])).IsEqualTo(string.Empty);
        await Assert.That(BrowserFilePicker.AcceptOf([new("All", ["*.*"])])).IsEqualTo(string.Empty);
        await Assert.That(BrowserFilePicker.AcceptOf([new("Named", ["readme"])])).IsEqualTo(string.Empty);
        await Assert.That(static () => BrowserFilePicker.AcceptOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that any patterns give a list the browser can read: empty, or endings that each start with a dot and name no folder.</summary>
    [Test]
    [Category("Fuzz")]
    public void AcceptOf_AnyPatterns_GivesEndingsOrNothing() =>
        Gen.String.Array[0, TextKinds.Length + 1].Sample(
            static patterns =>
            {
                var accept = BrowserFilePicker.AcceptOf([new("Any", patterns)]);
                return accept.Length == 0 || Array.TrueForAll(accept.Split(','), static ending => ending.StartsWith('.') && !ending.Contains('*', StringComparison.Ordinal));
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies that a window's pick copies each file under its own name, keeps two files of one name apart, and strips a folder from a name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_CopiesTheFilesWhereTheAppCanOpenThem()
    {
        var folder = Directory.CreateTempSubdirectory("hyperpresentation-picker-tests-").FullName;
        try
        {
            var canvas = new FakeCanvas();
            canvas.Picked.AddRange([new(Twice, [1]), new(Twice, [1, 1]), new("../up/b.md", [])]);
            var request = new FilePickerRequest(string.Empty, null, true, false, "Open") { Filters = TextKinds };
            var paths = await FirstAsync(BrowserFilePicker.Pick(canvas, request, folder)!);

            await Assert.That(canvas.Calls).Contains("pick True [.txt,.md,.note]");
            await Assert.That(paths.Select(static path => Path.GetFileName(path.AsSpan()).ToString())).IsEquivalentTo([Twice, Twice, "b.md"]);
            await Assert.That(paths.Distinct().Count()).IsEqualTo(paths.Length);
            await Assert.That(Array.TrueForAll(paths, path => path.StartsWith(folder, StringComparison.Ordinal))).IsTrue();
            await Assert.That((await File.ReadAllBytesAsync(paths[1])).Length).IsEqualTo(1 + 1);
            await Assert.That(await BrowserFilePicker.KeepAsync([new(string.Empty, [])], folder, CancellationToken.None)).Contains(static path => Path.GetFileName(path) == "file");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Verifies that a browser window opens files through the chooser, gives nothing when the person cancels, and leaves saving and folders to the app.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_PicksFilesToOpenOnly()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var cancelled = await FirstAsync(window.PickPaths(new(string.Empty, null, false, false, "Open"))!);

        await Assert.That(cancelled).IsEmpty();
        await Assert.That(canvas.Calls).Contains("pick False []");
        await Assert.That(window.PickPaths(new(string.Empty, "new.txt", false, false, "Save"))).IsNull();
        await Assert.That(window.PickPaths(new(string.Empty, null, false, true, "Folder"))).IsNull();
        await Assert.That(static () => BrowserFilePicker.Pick(null!, new(string.Empty, null, false, false, "Open"), string.Empty)).Throws<ArgumentNullException>();
        await Assert.That(() => BrowserFilePicker.Pick(canvas, null!, string.Empty)).Throws<ArgumentNullException>();
        await Assert.That(() => BrowserFilePicker.Pick(canvas, new(string.Empty, null, false, false, "Open"), null!)).Throws<ArgumentNullException>();
        await Assert.That(static async () => await BrowserFilePicker.KeepAsync(null!, string.Empty, CancellationToken.None)).Throws<ArgumentNullException>();
        await Assert.That(static async () => await BrowserFilePicker.KeepAsync([], null!, CancellationToken.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Waits for the first thing a pick gives.</summary>
    /// <param name="pick">The pick.</param>
    /// <returns>The paths.</returns>
    private static async Task<string[]> FirstAsync(IObservable<string[]> pick)
    {
        var first = new TaskCompletionSource<string[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var following = pick.Subscribe(paths => first.TrySetResult(paths), error => first.TrySetException(error));
        return await first.Task.WaitAsync(Limit);
    }
}
