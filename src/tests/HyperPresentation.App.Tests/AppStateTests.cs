// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.App.State;
using HyperPresentation.Core.Platform;

using HyperPresentation.Testing;

namespace HyperPresentation.App.Tests;

/// <summary>Checks the folders and files an app keeps its saved state in.</summary>
public sealed class AppStateTests
{
    /// <summary>The app's id.</summary>
    private const string Id = "org.example.app";

    /// <summary>A window's width.</summary>
    private const int Width = 300;

    /// <summary>A window's height.</summary>
    private const int Height = 200;

    /// <summary>A second window's width.</summary>
    private const int Other = 10;

    /// <summary>A second window's height.</summary>
    private const int Another = 20;

    /// <summary>The start of the name of a test's folder.</summary>
    private const string Prefix = "hpstate";

    /// <summary>A screen scale.</summary>
    private const int Doubled = 2;

    /// <summary>The most files of a fuzzed list.</summary>
    private const int MostFiles = 6;

    /// <summary>The most bytes of noise in a fuzzed file.</summary>
    private const int MostBytes = 40;

    /// <summary>Verifies an id that would leave the folder is refused.</summary>
    /// <param name="id">The id.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("..")]
    [Arguments(".")]
    [Arguments("a/b")]
    [Arguments("a\\b")]
    public async Task For_AnIdThatIsNoFolderName_Throws(string id) =>
        await Assert.That(() => AppFolders.ThrowIfNotFolderName(id)).Throws<ArgumentException>();

    /// <summary>Verifies a value is read back as written, and a missing or damaged file reads as nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteAsync_ThenRead_GivesTheValue()
    {
        var folder = Directory.CreateTempSubdirectory(Prefix).FullName;
        var file = Path.Combine(folder, "deeper", "window.json");
        var placement = new WindowPlacement(Width, Height, true);

        var missing = await AppStateFile.ReadAsync(file, AppStateJson.Default.WindowPlacement, CancellationToken.None);
        await AppStateFile.WriteAsync(file, placement, AppStateJson.Default.WindowPlacement, CancellationToken.None);
        await AppStateFile.WriteAsync(file, placement, AppStateJson.Default.WindowPlacement, CancellationToken.None);
        var read = await AppStateFile.ReadAsync(file, AppStateJson.Default.WindowPlacement, CancellationToken.None);
        await File.WriteAllTextAsync(file, "{", CancellationToken.None);
        var damaged = await AppStateFile.ReadAsync(file, AppStateJson.Default.WindowPlacement, CancellationToken.None);

        await Assert.That(missing).IsNull();
        await Assert.That(read).IsEqualTo(placement);
        await Assert.That(damaged).IsNull();
        await Assert.That(Directory.GetFiles(Path.GetDirectoryName(file)!)).HasSingleItem();
        Directory.Delete(folder, true);
    }

    /// <summary>Verifies a cancelled write leaves the file as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteAsync_Cancelled_LeavesTheFile()
    {
        var folder = Directory.CreateTempSubdirectory(Prefix).FullName;
        var file = Path.Combine(folder, "recent.json");
        await AppStateFile.WriteAsync(file, ["a"], AppStateJson.Default.StringArray, CancellationToken.None);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.That(async () => await AppStateFile.WriteAsync(file, ["b"], AppStateJson.Default.StringArray, cancelled.Token)).Throws<OperationCanceledException>();
        await Assert.That(await AppStateFile.ReadAsync(file, AppStateJson.Default.StringArray, CancellationToken.None)).IsEquivalentTo(["a"]);
        await Assert.That(Directory.GetFiles(folder)).HasSingleItem();
        Directory.Delete(folder, true);
    }

    /// <summary>Fuzzes the reader with any bytes: it gives a value or nothing and never throws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
public async Task ReadAsync_AnyBytes_NeverThrows()
{
    var folder = Directory.CreateTempSubdirectory(Prefix).FullName;
    var file = Path.Combine(folder, "any.json");
    await Gen.Byte.Array[0, MostBytes].SampleAsync(
        async bytes =>
        {
            await File.WriteAllBytesAsync(file, bytes);
            _ = await AppStateFile.ReadAsync(file, AppStateJson.Default.WindowPlacement, CancellationToken.None);
        },
        iter: FuzzCounts.Iterations,
        threads: 1);
    Directory.Delete(folder, true);
}

    /// <summary>Verifies the newest file is first, once, and the list keeps to its limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_PutsTheFileFirstOnce()
    {
        string[] files = ["a", "b", "c"];

        await Assert.That(RecentFiles.Add(files, "c", MostFiles, StringComparison.Ordinal)).IsEquivalentTo(["c", "a", "b"]);
        await Assert.That(RecentFiles.Add(files, "d", 1 + 1, StringComparison.Ordinal)).IsEquivalentTo(["d", "a"]);
        await Assert.That(RecentFiles.Add(files, "d", 0, StringComparison.Ordinal)).IsEmpty();
        await Assert.That(RecentFiles.Remove(files, "b", StringComparison.Ordinal)).IsEquivalentTo(["a", "c"]);
        await Assert.That(RecentFiles.Remove(files, "B", StringComparison.OrdinalIgnoreCase)).IsEquivalentTo(["a", "c"]);
    }

    /// <summary>Fuzzes the list: after any adds it holds no file twice, no more than the limit, and the last added first.</summary>
    [Test]
    [Category("Fuzz")]
    public void Add_AnyFiles_KeepsTheRules() =>
        Gen.Select(Gen.Int[1, MostFiles], Gen.Int[0, MostFiles].Array[1, MostFiles + MostFiles]).Sample(
            static (limit, added) =>
            {
                string[] files = [];
                foreach (var number in added)
                {
                    var name = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    files = RecentFiles.Add(files, name, limit, StringComparison.Ordinal);
                    if (files.Length > limit || files[0] != name || files.Distinct(StringComparer.Ordinal).Count() != files.Length)
                    {
                        throw new InvalidOperationException(string.Join(',', files));
                    }
                }
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Verifies a placement keeps the restored size while maximized, and restores through the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Placement_OfAWindow_IsItsRestoredSize()
    {
        using var window = new FakeWindow(Width * Doubled, Height * Doubled) { Scale = Doubled };
        var normal = WindowPlacement.Of(window, WindowPlacement.Unknown);
        window.IsMaximized = true;
        var maximized = WindowPlacement.Of(window, normal);
        window.IsMaximized = false;
        window.IsFullScreen = true;
        var full = WindowPlacement.Of(window, maximized);
        window.IsFullScreen = false;
        window.ClientSize = default;
        var empty = WindowPlacement.Of(window, maximized);
        window.Scale = 0;
        window.ClientSize = new(Other, Another);
        var unscaled = WindowPlacement.Of(window, normal);

        await Assert.That(normal).IsEqualTo(new(Width, Height, false));
        await Assert.That(maximized).IsEqualTo(new(Width, Height, true));
        await Assert.That(full).IsEqualTo(maximized);
        await Assert.That(empty).IsEqualTo(normal);
        await Assert.That(unscaled).IsEqualTo(new(Other, Another, false));
    }

    /// <summary>Verifies a placement sizes a window in the units a window is sized in, whatever its scale, maximizes it, and leaves one nothing is known of.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restore_PutsTheWindowAsItWas()
    {
        using var window = new FakeWindow(Width, Height) { Scale = Doubled };

        new WindowPlacement(Width, Height, true).Restore(window);
        await Assert.That(window.AskedSize).IsEqualTo(new(Width, Height));
        await Assert.That(window.MaximizedAsked).IsEquivalentTo([true]);

        WindowPlacement.Unknown.Restore(window);
        new WindowPlacement(Other, Another, false).Restore(window);
        await Assert.That(window.AskedSize).IsEqualTo(new(Other, Another));
        await Assert.That(window.MaximizedAsked).HasSingleItem();
    }
}
