// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using AppKit;
using Foundation;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>
/// The object that receives the menus' delegate calls and the items' actions and hands them to the menu bar. It derives from
/// <see cref="NSObject"/> because the macOS bindings only let an <see cref="NSObject"/> subclass export methods to Objective-C.
/// </summary>
/// <param name="actions">What the menu bar does for each call, until it is disposed.</param>
[Register("HyperPresentationMenuTarget")]
[DebuggerDisplay("CocoaMenuTarget: attached {_actions is not null}")]
public sealed class CocoaMenuTarget(CocoaMenuActions actions) : NSObject, INSMenuDelegate
{
    /// <summary>What the menu bar does for each call, or <see langword="null"/> once it is disposed, after which AppKit's late calls do nothing.</summary>
    private CocoaMenuActions? _actions = actions;

    /// <summary>Fills a menu just before it opens.</summary>
    /// <param name="menu">The menu.</param>
    [Export("menuNeedsUpdate:")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MenuNeedsUpdate(NSMenu menu) => _actions?.Fill(menu);

    /// <summary>Runs the item chosen.</summary>
    /// <param name="item">The menu item.</param>
    [Export("itemChosen:")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ItemChosen(NSMenuItem item) => _actions?.Choose(item.Tag);

    /// <summary>Asks the window to close, as Quit does.</summary>
    /// <param name="item">The menu item.</param>
    [Export("quitChosen:")]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void QuitChosen(NSMenuItem item) => _actions?.Quit();

    /// <summary>Lets go of the menu bar once it is disposed.</summary>
    public void Detach() => _actions = null;
}
