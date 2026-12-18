// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>The functions AppKit calls as the methods of the menu target class.</summary>
/// <remarks>
/// Part of the native layer: it is internal because AppKit reaches the methods only through raw function pointers, which outside code
/// must never touch. <see cref="CocoaMenuTarget"/> is the public type above it. It stays unsafe because <c>UnmanagedCallersOnly</c>
/// methods are reached only through <c>&amp;Method</c>; a <c>[LibraryImport]</c> only calls out, so it cannot be a method's body, and a
/// delegate would add a marshalling stub to every call and need rooting. Each method takes the object and the selector first, as every
/// Objective-C method implementation does, and an exception that escaped one would end the process, so each only reads a handle and
/// hands it to managed code that does not throw on its own.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static unsafe class CocoaMenuCallbacks
{
    /// <summary>The type encoding of a method that takes one object and returns nothing.</summary>
    private const string TakesObject = "v@:@";

    /// <summary>Gets the methods to add to the target class.</summary>
    /// <returns>The methods.</returns>
    internal static ObjectiveCMethod[] Methods() =>
    [
        new(CocoaSelectors.MenuNeedsUpdate, (nint)(delegate* unmanaged<nint, nint, nint, void>)&MenuNeedsUpdate, TakesObject),
        new(CocoaSelectors.ItemChosen, (nint)(delegate* unmanaged<nint, nint, nint, void>)&ItemChosen, TakesObject),
        new(CocoaSelectors.QuitChosen, (nint)(delegate* unmanaged<nint, nint, nint, void>)&QuitChosen, TakesObject),
    ];

    /// <summary>The body of <c>menuNeedsUpdate:</c>.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="menu">The menu about to open.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void MenuNeedsUpdate(nint target, nint selector, nint menu) => CocoaMenuTarget.MenuNeedsUpdate(new(target), new(menu));

    /// <summary>The body of <c>itemChosen:</c>.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="item">The chosen item.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void ItemChosen(nint target, nint selector, nint item) => CocoaMenuTarget.ItemChosen(new(target), new(item));

    /// <summary>The body of <c>quitChosen:</c>.</summary>
    /// <param name="target">The target object.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="item">The Quit item.</param>
    [UnmanagedCallersOnly]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void QuitChosen(nint target, nint selector, nint item) => CocoaMenuTarget.QuitChosen(new(target));
}
