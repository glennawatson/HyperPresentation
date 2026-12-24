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

    /// <summary>What the name of each test's own folder starts with.</summary>
    private const string FolderStart = "hyperpresentation-picker-tests-";

    /// <summary>The most looks a save that is expected to finish is given.</summary>
    private const int MostLooks = 2000;

    /// <summary>What the app writes into a file it saves.</summary>
    private static readonly byte[] Written = [1, 2, 3, 4, 5];

    /// <summary>The time between looks at a file being saved, short so the tests are quick.</summary>
    private static readonly TimeSpan Look = TimeSpan.FromMilliseconds(5);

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
        await Assert.That(BrowserFilePicker.AcceptOf([new("Archives", ["*.tar.gz", "*.c++"])])).IsEqualTo(".tar.gz,.c++");

        // A comma would split one ending into two in the browser's list, so such a kind takes any file.
        await Assert.That(BrowserFilePicker.AcceptOf([new("Odd", ["*.a,b"])])).IsEqualTo(string.Empty);
        await Assert.That(static () => BrowserFilePicker.AcceptOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that any patterns give a list the browser can read: empty, or endings that each start with a dot and name no folder.</summary>
    [Test]
    [Category("Fuzz")]
    public void AcceptOf_AnyPatterns_GivesEndingsOrNothing() =>
        Gen.OneOf(Gen.String, Gen.String.Select(static text => $"*.{text}")).Array[0, TextKinds.Length + 1].Sample(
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
        var folder = Directory.CreateTempSubdirectory(FolderStart).FullName;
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

    /// <summary>Verifies that a save gives the app one file to write, named as asked with any folder stripped, and hands what the app wrote to the person.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Pick_ToSave_HandsWhatTheAppWroteToThePerson()
    {
        var folder = Directory.CreateTempSubdirectory(FolderStart).FullName;
        try
        {
            var canvas = new FakeCanvas();
            var paths = await FirstAsync(BrowserFilePicker.Pick(canvas, new(string.Empty, "../up/notes.txt", false, false, "Save"), folder)!);
            var unnamed = await FirstAsync(BrowserFilePicker.Pick(new FakeCanvas(), new(string.Empty, string.Empty, false, false, "Save"), folder)!);
            await File.WriteAllBytesAsync(paths[0], Written);
            await canvas.Downloaded.Task.WaitAsync(Limit);

            using (Assert.Multiple())
            {
                await Assert.That(paths).Count().IsEqualTo(1);
                await Assert.That(paths[0]).StartsWith(folder);
                await Assert.That(Path.GetFileName(paths[0])).IsEqualTo("notes.txt");
                await Assert.That(Path.GetFileName(unnamed[0])).IsEqualTo("file");
                await Assert.That(canvas.Downloads).Count().IsEqualTo(1);
                await Assert.That(canvas.Downloads[0].Name).IsEqualTo("notes.txt");
                await Assert.That(canvas.Downloads[0].Bytes).IsEquivalentTo(Written);
                await Assert.That(canvas.Calls).DoesNotContain("pick False []");
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Verifies that a file being saved is handed over once written and then removed, and that a file never written, or taken away, is given up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SendWhenWritten_WaitsForTheFileAndGivesUpWithoutOne()
    {
        const int FewLooks = 3;
        var folder = Directory.CreateTempSubdirectory(FolderStart).FullName;
        try
        {
            var canvas = new FakeCanvas();
            var written = Path.Combine(folder, "written.bin");
            var never = Path.Combine(folder, "never.bin");
            await File.WriteAllBytesAsync(written, Written);

            var sent = await BrowserFilePicker.SendWhenWrittenAsync(canvas, written, Look, MostLooks, TimeProvider.System, CancellationToken.None);
            var gaveUp = await BrowserFilePicker.SendWhenWrittenAsync(canvas, never, Look, FewLooks, TimeProvider.System, CancellationToken.None);

            // A file the app still holds for itself alone can be seen but not read, as one taken away after the look cannot.
            var held = Path.Combine(folder, "held.bin");
            await File.WriteAllBytesAsync(held, Written);
            bool unreadable;
            await using (new FileStream(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                unreadable = await BrowserFilePicker.SendWhenWrittenAsync(canvas, held, Look, MostLooks, TimeProvider.System, CancellationToken.None);
            }

            using (Assert.Multiple())
            {
                await Assert.That(sent).IsTrue();
                await Assert.That(gaveUp).IsFalse();
                await Assert.That(unreadable).IsFalse();
                await Assert.That(File.Exists(written)).IsFalse();
                await Assert.That(canvas.Downloads).Count().IsEqualTo(1);
                await Assert.That(static async () => await BrowserFilePicker.SendWhenWrittenAsync(null!, string.Empty, Look, 1, TimeProvider.System, CancellationToken.None))
                    .Throws<ArgumentNullException>();
                await Assert.That(async () => await BrowserFilePicker.SendWhenWrittenAsync(canvas, null!, Look, 1, TimeProvider.System, CancellationToken.None))
                    .Throws<ArgumentNullException>();
                await Assert.That(async () => await BrowserFilePicker.SendWhenWrittenAsync(canvas, written, Look, 1, null!, CancellationToken.None))
                    .Throws<ArgumentNullException>();
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>Verifies that a browser window opens files through the chooser, gives nothing when the person cancels, saves by handing a file over, and leaves folders to the app.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_PicksFilesToOpenAndToSave()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        var cancelled = await FirstAsync(window.PickPaths(new(string.Empty, null, false, false, "Open"))!);

        await Assert.That(cancelled).IsEmpty();
        await Assert.That(canvas.Calls).Contains("pick False []");
        var saved = await FirstAsync(window.PickPaths(new(string.Empty, "new.txt", false, false, "Save"))!);
        Directory.Delete(Path.GetDirectoryName(saved[0])!, recursive: true);

        await Assert.That(Path.GetFileName(saved[0])).IsEqualTo("new.txt");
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
