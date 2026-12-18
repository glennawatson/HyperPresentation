// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Testing.Cocoa;

namespace HyperPresentation.Platform.MacOS.Tests;

/// <summary>
/// The object AppKit calls when a menu opens or an item is chosen. Real menus are driven through CocoaWindow's tests; these cover
/// calls for menus and items the bar never made, and calls that arrive after the menu bar is gone.
/// </summary>
public sealed class CocoaMenuBarTests
{
    /// <summary>A tag no item of an open menu has.</summary>
    private const nint StrayTag = 999;

    /// <summary>A menu the bar did not make and an item with a stray tag do nothing, Quit asks once, and nothing reaches a disposed bar.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task TargetHandsOnlyKnownCallsToTheBar()
    {
        var quits = await MainThread.RunAsync(static () =>
        {
            var asked = new int[1];
            using var bar = new CocoaMenuBar(() => asked[0]++);
            using var target = new CocoaMenuTarget(new ObjectiveCRuntimeHolds(), new(bar.Fill, bar.Choose, bar.Quit, bar.Keep));
            using var stranger = new NSMenu();
            using var item = new NSMenuItem(StrayTag);
            var menu = stranger.Object;
            var chosen = item.Object;
            CocoaMenuTarget.MenuNeedsUpdate(target.Object, menu);
            CocoaMenuTarget.ItemChosen(target.Object, chosen);
            CocoaMenuTarget.QuitChosen(target.Object);
            target.Detach();
            CocoaMenuTarget.MenuNeedsUpdate(target.Object, menu);
            CocoaMenuTarget.ItemChosen(target.Object, chosen);
            CocoaMenuTarget.QuitChosen(target.Object);
            return asked[0] + (CocoaMenuTarget.ActionsOf(target.Object) is null ? 0 : 1);
        });

        await Assert.That(quits).IsEqualTo(1);
    }

    /// <summary>An action that throws inside AppKit's call is kept, not let out through AppKit, and thrown once from managed code.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ThrowingActionIsKeptAndThrownOnce()
    {
        var thrown = await MainThread.RunAsync(static () =>
        {
            using var bar = new CocoaMenuBar(static () => throw new InvalidOperationException("Quit failed."));
            using var target = new CocoaMenuTarget(new ObjectiveCRuntimeHolds(), new(bar.Fill, bar.Choose, bar.Quit, bar.Keep));
            CocoaMenuTarget.QuitChosen(target.Object);
            CocoaMenuTarget.QuitChosen(target.Object);
            return Throws(bar) + Throws(bar);
        });

        using (Assert.Multiple())
        {
            await Assert.That(thrown).IsEqualTo(1);
            await Assert.That(static () => new CocoaMenuBar(static () => { }).Keep(null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Asks a menu bar to throw what it kept.</summary>
    /// <param name="bar">The menu bar.</param>
    /// <returns>1 when it threw the kept failure, otherwise 0.</returns>
    private static int Throws(CocoaMenuBar bar)
    {
        try
        {
            bar.ThrowKeptFailure();
            return 0;
        }
        catch (InvalidOperationException)
        {
            return 1;
        }
    }
}
