// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;
using HyperPresentation.Platform.MacOS.Cocoa;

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
        if (!MainThread.HasAppKitLoop)
        {
            Skip.Test("Menus are made on the main thread, which runs AppKit only in the .NET 11 test app.");
            return;
        }

        var quits = await MainThread.RunAsync(static () =>
        {
            var asked = new int[1];
            using var bar = new CocoaMenuBar(() => asked[0]++);
            using var target = new CocoaMenuTarget(new(bar.Fill, bar.Choose, bar.Quit));
            using var stranger = new NSMenu();
            using var item = new NSMenuItem { Tag = StrayTag };
            target.MenuNeedsUpdate(stranger);
            target.ItemChosen(item);
            target.QuitChosen(item);
            target.Detach();
            target.MenuNeedsUpdate(stranger);
            target.ItemChosen(item);
            target.QuitChosen(item);
            return asked[0];
        });

        await Assert.That(quits).IsEqualTo(1);
    }
}
