// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks what a browser window makes of its page: a person leaving, files dropped on it, and its address moving.</summary>
public sealed class BrowserWindowPageTests
{
    /// <summary>Where a drop lands, across.</summary>
    private const int DropX = 30;

    /// <summary>Where a drop lands, down.</summary>
    private const int DropY = 40;

    /// <summary>The name two kept files share.</summary>
    private const string SameName = "same.txt";

    /// <summary>What the page is told when a close is refused.</summary>
    private const string KeepOpen = "keep open";

    /// <summary>What a dropped file holds.</summary>
    private static readonly byte[] DroppedBytes = [1, 2];

    /// <summary>Verifies a person leaving the page asks whoever runs the window, and that a refusal tells the page to keep open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Leaving_AsksToCloseAndARefusalKeepsThePageOpen()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        IPlatformWindow platform = window;
        var asked = 0;
        using var closing = window.CloseRequested.SubscribeSafe(_ => asked++);

        canvas.Queue(BrowserEventKind.CloseAsked);
        window.PumpEvents(0);
        var keptBeforeRefusal = canvas.Calls.Contains(KeepOpen);
        platform.CloseRefused();

        using (Assert.Multiple())
        {
            await Assert.That(asked).IsEqualTo(1);
            await Assert.That(keptBeforeRefusal).IsFalse();
            await Assert.That(canvas.Calls).Contains(KeepOpen);
        }
    }

    /// <summary>Verifies dropped files are copied where the app can open them and told with the place they landed, and a drop of nothing is not told.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drop_CopiesTheFilesAndTellsWhereTheyLanded()
    {
        var canvas = new FakeCanvas();
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        List<string[]> lists = [];
        List<DroppedFiles> drops = [];
        using var listed = window.FileDrops.SubscribeSafe(lists.Add);
        using var dropped = window.Drops.SubscribeSafe(drops.Add);
        canvas.Dropped.Enqueue([new("../up/a.txt", DroppedBytes), new("b.bin", [])]);

        canvas.Queue(BrowserEventKind.Drop, DropX, DropY);
        canvas.Queue(BrowserEventKind.Drop, DropX, DropY);
        window.PumpEvents(0);
        var paths = drops.Count == 1 ? drops[0].Paths : [];
        var first = paths.Length > 0 ? await File.ReadAllBytesAsync(paths[0]) : [];
        foreach (var path in paths)
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }

        using (Assert.Multiple())
        {
            await Assert.That(drops).Count().IsEqualTo(1);
            await Assert.That(lists).Count().IsEqualTo(1);
            await Assert.That(string.Join(' ', paths.Select(Path.GetFileName))).IsEqualTo("a.txt b.bin");
            await Assert.That(first).IsEquivalentTo(DroppedBytes);
            await Assert.That(drops.Count == 1 ? drops[0].Position : default).IsEqualTo(new(DropX, DropY));
            await Assert.That(lists.Count == 1 ? lists[0] : []).IsEquivalentTo(paths);
        }
    }

    /// <summary>Verifies the window reads its place from the page's address, tells each move of it, and moves it when the app moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Place_FollowsThePagesAddress()
    {
        const string Linked = "library/42";
        const string Moved = "notes";
        var canvas = new FakeCanvas { Place = Linked };
        using var bridge = new BrowserAccessibilityBridge(new FakeAriaPage());
        using var window = new BrowserWindow(canvas, RenderBackendPreference.Cpu, bridge);
        List<string> places = [];
        using var following = window.PlaceChanged.SubscribeSafe(places.Add);
        var opened = window.Place;

        canvas.Place = string.Empty;
        canvas.Queue(BrowserEventKind.Place);
        window.PumpEvents(0);
        window.SetPlace(Moved);

        using (Assert.Multiple())
        {
            await Assert.That(opened).IsEqualTo(Linked);
            await Assert.That(places).IsEquivalentTo([string.Empty]);
            await Assert.That(window.Place).IsEqualTo(Moved);
            await Assert.That(canvas.Calls).Contains($"place {Moved}");
            await Assert.That(() => window.SetPlace(null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies files held in memory are copied at once, each under its own name in a folder of its own, and that nothing is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keep_CopiesFilesAtOnce()
    {
        var folder = Directory.CreateTempSubdirectory("hyperpresentation-drop-tests-").FullName;
        try
        {
            var paths = BrowserFilePicker.Keep([new(SameName, [1]), new(SameName, DroppedBytes), new(string.Empty, [])], folder);

            using (Assert.Multiple())
            {
                await Assert.That(string.Join(' ', paths.Select(Path.GetFileName))).IsEqualTo($"{SameName} {SameName} file");
                await Assert.That(paths.Distinct().Count()).IsEqualTo(paths.Length);
                await Assert.That(await File.ReadAllBytesAsync(paths[1])).IsEquivalentTo(DroppedBytes);
                await Assert.That(static () => BrowserFilePicker.Keep(null!, string.Empty)).Throws<ArgumentNullException>();
                await Assert.That(static () => BrowserFilePicker.Keep([], null!)).Throws<ArgumentNullException>();
            }
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
