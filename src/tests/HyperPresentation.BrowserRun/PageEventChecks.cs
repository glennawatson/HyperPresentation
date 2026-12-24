// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Platform.Browser;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.BrowserRun;

/// <summary>Checks what a real page tells a window: its person leaving, a file dropped on its canvas, and its address moving.</summary>
/// <param name="canvas">The id of the window's canvas.</param>
/// <param name="platform">The window, as the platform made it.</param>
/// <param name="window">The window, as the app sees it.</param>
internal sealed class PageEventChecks(string canvas, BrowserWindow platform, UiWindow window)
{
    /// <summary>Where the file is dropped, across.</summary>
    private const int DropX = 12;

    /// <summary>Where the file is dropped, down.</summary>
    private const int DropY = 9;

    /// <summary>The dropped file's name.</summary>
    private const string DroppedName = "dropped.txt";

    /// <summary>What the dropped file holds.</summary>
    private const string DroppedText = "dropped on the canvas";

    /// <summary>The place a link opens.</summary>
    private const string Linked = "library/42";

    /// <summary>The place the app moves to.</summary>
    private const string Moved = "notes";

    /// <summary>Runs each check and writes its line.</summary>
    /// <param name="report">The report each check writes its line in.</param>
    /// <returns>A task that completes when the checks have run.</returns>
    internal async Task RunAllAsync(BrowserRunReport report)
    {
        await report.RunAsync(BrowserRunChecks.WindowWarnsBeforeLeaving, WarnsBeforeLeaving);
        await report.RunAsync(BrowserRunChecks.WindowTakesDroppedFiles, TakesDroppedFilesAsync);
        await report.RunAsync(BrowserRunChecks.WindowFollowsAddress, FollowsAddressAsync);
    }

    /// <summary>
    /// Checks that an app which keeps its window open has the page ask the browser to stop its person leaving, and that the window
    /// stays open. The answer has to be given while the browser is still asking, so it is read as the leaving returns.
    /// </summary>
    /// <returns>A completed task.</returns>
    private Task WarnsBeforeLeaving()
    {
        var asked = 0;
        using var refusing = window.CloseRequested.SubscribeSafe(request =>
        {
            asked++;
            request.Cancel = true;
        });

        var stopped = PageMethods.Leave();

        Expect.That(asked == 1, $"Leaving should ask the app once, not {asked} times.");
        Expect.That(stopped, "An app that keeps its window open should have the browser ask its person whether to leave.");
        Expect.That(window.IsOpen, "A window whose close was refused should stay open.");
        return Task.CompletedTask;
    }

    /// <summary>Checks that a file dropped on the canvas reaches the app as a file it can open, with the place it was dropped.</summary>
    /// <returns>A task that completes when the check has run.</returns>
    private async Task TakesDroppedFilesAsync()
    {
        var drops = new List<DroppedFiles>();
        using var dropping = platform.Drops.SubscribeSafe(drops.Add);

        var taken = PageMethods.DropFile(canvas, DroppedName, DroppedText, DropX, DropY);
        Expect.That(taken, "The canvas should take a drag of files, or a browser opens the file in place of the app.");
        await Expect.EventuallyAsync(() => drops.Count == 1, "the dropped file should arrive");

        var path = drops[0].Paths.Length == 1 ? drops[0].Paths[0] : string.Empty;
        Expect.That(Path.GetFileName(path) == DroppedName, $"The file should keep its name, not be {path}.");
        var held = await File.ReadAllTextAsync(path, Encoding.UTF8, CancellationToken.None);
        Expect.That(held == DroppedText, $"The file should hold what was dropped, not {held}.");
        Expect.That(drops[0].Position.X > 0 && drops[0].Position.Y > 0, $"The drop should say where it landed, not {drops[0].Position}.");
        Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
    }

    /// <summary>
    /// Checks that a link's place reaches the window, that the app moving writes the address and adds a step to the browser's
    /// history, and that the browser's Back returns to the place before.
    /// </summary>
    /// <returns>A task that completes when the check has run.</returns>
    private async Task FollowsAddressAsync()
    {
        var places = new List<string>();
        using var following = platform.PlaceChanged.SubscribeSafe(places.Add);

        PageMethods.GoTo(Linked);
        await Expect.EventuallyAsync(() => places.Count == 1, "a link's place should arrive");
        Expect.That(places[0] == Linked && platform.Place == Linked, $"The place should be {Linked}, not {places[0]}.");

        platform.SetPlace(Moved);
        Expect.That(PageMethods.AddressPlace() == $"#{Moved}", $"The address should name the place the app moved to, not {PageMethods.AddressPlace()}.");
        Expect.That(places.Count == 1, "A move the app makes is not told back to it.");

        PageMethods.GoBack();
        await Expect.EventuallyAsync(() => places.Count == 1 + 1, "Back should return to the place before");
        Expect.That(places[1] == Linked, $"Back should return to {Linked}, not {places[1]}.");

        // The address is left as it was found, for the checks that follow.
        platform.SetPlace(string.Empty);
        Expect.That(PageMethods.AddressPlace().Length == 0, "The app's start should have no place in the address.");
    }
}
