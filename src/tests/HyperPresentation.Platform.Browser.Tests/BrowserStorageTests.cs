// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that an app's files are copied back from a page's storage and out to it, against a storage with no page.</summary>
public sealed class BrowserStorageTests
{
    /// <summary>The name of the settings file in the tests.</summary>
    private const string Settings = ".config/app/settings.json";

    /// <summary>The name of a file the tests make after the storage started.</summary>
    private const string State = "state.bin";

    /// <summary>The runs of the fuzz test, each of which makes two folders.</summary>
    private const int FuzzIterations = 200;

    /// <summary>The longest name and file in the fuzz test.</summary>
    private const int FuzzLength = 12;

    /// <summary>What is in the settings file as the storage opens.</summary>
    private static readonly byte[] First = "first"u8.ToArray();

    /// <summary>What a test writes to a file after the storage started.</summary>
    private static readonly byte[] Second = "second, and longer"u8.ToArray();

    /// <summary>The calls that reach the page when one file is made, one changed and one deleted.</summary>
    private static readonly string[] ThreeChanges = [$"write {State}", $"write {Settings}", $"delete {State}"];

    /// <summary>Verifies that the kept files are in the folder before the app reads one, and that the page then lets go of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_CopiesKeptFilesIntoTheFolder()
    {
        using var folder = new TemporaryFolder();
        var page = new FakePageStorage();
        page.Open(Settings, First);
        page.Open("top.bin", []);

        _ = BrowserStorage.Start(page, folder.Path);

        await Assert.That(await File.ReadAllBytesAsync(folder.File(Settings))).IsEquivalentTo(First);
        await Assert.That(File.Exists(folder.File("top.bin"))).IsTrue();
        await Assert.That(page.IsReleased).IsTrue();
        await Assert.That(page.Changed is not null).IsTrue();
    }

    /// <summary>Verifies that a kept name that would leave the folder writes nothing, so a page's storage cannot place a file elsewhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_SkipsANameThatLeavesTheFolder()
    {
        using var folder = new TemporaryFolder();
        var inner = folder.File("inner/kept.bin");
        var page = new FakePageStorage();
        page.Open("../outside.bin", First);

        _ = BrowserStorage.Start(page, Path.GetDirectoryName(inner)!);

        await Assert.That(File.Exists(folder.File("outside.bin"))).IsFalse();
    }

    /// <summary>Verifies that a browser with no file system for the page is never asked to say when files change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Start_WithNoFileSystem_DoesNotWatch()
    {
        using var folder = new TemporaryFolder();
        var page = new FakePageStorage { Keeps = false };

        _ = BrowserStorage.Start(page, folder.Path);

        await Assert.That(page.Changed is null).IsTrue();
    }

    /// <summary>Verifies that a restored file that did not change is not written again, and that a missing folder is no failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaveChanged_WritesNothingWhenNothingChanged()
    {
        using var folder = new TemporaryFolder();
        var page = new FakePageStorage();
        page.Open(Settings, First);
        var storage = BrowserStorage.Start(page, folder.Path);

        storage.SaveChanged();
        await Assert.That(page.Calls).IsEmpty();

        var none = new FakePageStorage();
        BrowserStorage.Start(none, Path.Combine(folder.Path, "never-made")).SaveChanged();
        await Assert.That(none.Calls).IsEmpty();
    }

    /// <summary>Verifies that a new file, a changed file and a deleted file each reach the page once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaveChanged_SendsNewChangedAndDeletedFiles()
    {
        using var folder = new TemporaryFolder();
        var page = new FakePageStorage();
        page.Open(Settings, First);
        var storage = BrowserStorage.Start(page, folder.Path);

        await File.WriteAllBytesAsync(folder.File(State), Second);
        storage.SaveChanged();
        await Assert.That(page.Kept[State]).IsEquivalentTo(Second);

        await File.WriteAllBytesAsync(folder.File(Settings), Second);
        storage.SaveChanged();
        await Assert.That(page.Kept[Settings]).IsEquivalentTo(Second);

        File.Delete(folder.File(State));
        storage.SaveChanged();
        storage.SaveChanged();
        await Assert.That(page.Calls).IsEquivalentTo(ThreeChanges);
        await Assert.That(page.Kept.ContainsKey(State)).IsFalse();
    }

    /// <summary>Verifies which names stand for a file inside the folder.</summary>
    /// <param name="name">The kept name.</param>
    /// <param name="inside">Whether the name stands for a file inside the folder.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("a.json", true)]
    [Arguments("a/b/c.json", true)]
    [Arguments("../a.json", false)]
    [Arguments("a/../../b.json", false)]
    [Arguments("", false)]
    [Arguments(".", false)]
    [Arguments("../root-other/a.json", false)]
    public async Task PathOf_KeepsToTheFolder(string name, bool inside)
    {
        var root = Path.Combine(Path.GetTempPath(), "root");

        await Assert.That(BrowserStorage.PathOf(root, name) is not null).IsEqualTo(inside);
    }

    /// <summary>Verifies with random names that a path is never given outside the folder, and that a file saved is the file restored.</summary>
    [Test]
    public void AnyName_StaysInsideAndRoundTrips() =>
        Gen.Select(Gen.String[Gen.Char["ab./"], 1, FuzzLength], Gen.Byte.Array[0, FuzzLength]).Sample(
            static item =>
            {
                var (name, bytes) = item;
                using var folder = new TemporaryFolder();
                if (BrowserStorage.PathOf(folder.Path, name) is not { } path)
                {
                    return true;
                }

                // A name that ends at a folder stands for no file, and is only checked for where it points. So is one with a
                // part that ends in a dot: a page's file system holds it, but Windows, where these tests also run, drops the dot.
                var inside = path.StartsWith($"{folder.Path}{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
                var held = !name.EndsWith('/') && !Array.Exists(name.Split('/'), static part => part.EndsWith('.'));
                return inside && (!held || RoundTrips(folder.Path, path, bytes));
            },
            iter: FuzzIterations);

    /// <summary>Saves one file through a storage, restores it into another folder and compares.</summary>
    /// <param name="root">The folder the file is saved from.</param>
    /// <param name="path">The file.</param>
    /// <param name="bytes">What is in the file.</param>
    /// <returns><see langword="true"/> when the restored file holds the same bytes.</returns>
    private static bool RoundTrips(string root, string path, byte[] bytes)
    {
        var page = new FakePageStorage();
        var storage = BrowserStorage.Start(page, root);
        _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        storage.SaveChanged();

        using var restored = new TemporaryFolder();
        var kept = new FakePageStorage();
        foreach (var (keptName, keptBytes) in page.Kept)
        {
            kept.Open(keptName, keptBytes);
        }

        _ = BrowserStorage.Start(kept, restored.Path);
        var copy = Path.Combine(restored.Path, Path.GetRelativePath(root, path));
        return File.Exists(copy) && File.ReadAllBytes(copy).AsSpan().SequenceEqual(bytes);
    }

    /// <summary>A folder of a test's own, removed with what is in it when the test ends.</summary>
    private sealed class TemporaryFolder : IDisposable
    {
        /// <summary>Gets the folder's path.</summary>
        public string Path { get; } = Directory.CreateTempSubdirectory("hyperpresentation-storage-").FullName;

        /// <summary>Finds a file of the folder by its kept name, making the folders above it.</summary>
        /// <param name="name">The kept name.</param>
        /// <returns>The file's path.</returns>
        public string File(string name)
        {
            var path = System.IO.Path.Combine(Path, name.Replace('/', System.IO.Path.DirectorySeparatorChar));
            _ = Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            return path;
        }

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(Path, true);
    }
}
