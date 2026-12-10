// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using MacNative = HyperPresentation.Platform.MacOS.Cocoa.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// The object AppKit calls when a menu opens or an item is chosen. Real menus are driven through CocoaWindow's tests; these cover a
/// second registration and calls that arrive after the menu bar is gone. They run only on macOS.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class CocoaMenuBarTests
{
    /// <summary>Why a test is skipped off macOS.</summary>
    private const string MacOnly = "AppKit only runs on macOS.";

    /// <summary>Registering the target class again finds the class already registered.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task RegisteringAgainFindsTheClass()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(MacOnly);
            return;
        }

        // The class is registered once, by the static property, before it is asked for again; calling the registration while
        // another test first reads the property would race it, and both would make a class.
        var registered = CocoaMenuBar.TargetClass;

        await Assert.That(CocoaMenuBar.RegisterTargetClass()).IsEqualTo(registered);
    }

    /// <summary>A menu opening, an item chosen or Quit chosen after the menu bar is gone does nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task CallsWithNoMenuBarDoNothing()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test(MacOnly);
            return;
        }

        // A target whose slot for the menu bar's handle is still empty, as it is once the menu bar is disposed.
        var target = MacNative.Send(MacNative.CreateInstance(CocoaMenuBar.TargetClass, (nuint)nint.Size), Selectors.Init);
        try
        {
            MacNative.SendVoid(target, Selectors.MenuNeedsUpdate, 0);
            MacNative.SendVoid(target, Selectors.ItemChosen, 0);
            MacNative.SendVoid(target, Selectors.QuitChosen, 0);
        }
        finally
        {
            MacNative.SendVoid(target, Selectors.Release);
        }

        await Assert.That(target).IsNotEqualTo(0);
    }
}
