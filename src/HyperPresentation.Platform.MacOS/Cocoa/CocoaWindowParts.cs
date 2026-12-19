// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>Makes the Cocoa objects a window needs.</summary>
internal static class CocoaWindowParts
{
    /// <summary>The first window width in points.</summary>
    private const double InitialWidth = 1024;

    /// <summary>The first window height in points.</summary>
    private const double InitialHeight = 768;

    /// <summary>The style of a window with a title, a close button, a minimise button and a resizable frame.</summary>
    private const CocoaWindowStyle WindowStyle = CocoaWindowStyle.Titled | CocoaWindowStyle.Closable | CocoaWindowStyle.Miniaturizable | CocoaWindowStyle.Resizable;

    /// <summary>The <c>NSBackingStoreBuffered</c> backing every window uses.</summary>
    private const nuint BufferedBacking = 2;

    /// <summary>Makes the native window, an instance of the hosted window class.</summary>
    /// <param name="hostedClass">The class.</param>
    /// <returns>The window, which the caller owns, or none.</returns>
    internal static ObjectiveCObject MakeWindow(ObjectiveCClass hostedClass) =>
        new(NativeMethods.SendInitWindow(
            ObjectiveCMessages.Send(hostedClass.AsObject, CocoaSelectors.Alloc).ToPointer(),
            CocoaSelectors.InitWindow.ToPointer(),
            new(0, 0, InitialWidth, InitialHeight),
            (nuint)WindowStyle,
            BufferedBacking,
            0));

    /// <summary>Makes the tracking area that follows the view's visible area and reports the pointer leaving it.</summary>
    /// <param name="view">The view, which the area reports to.</param>
    /// <returns>The tracking area, which the caller owns, or none.</returns>
    internal static ObjectiveCObject MakeTrackingArea(ObjectiveCObject view) =>
        new(NativeMethods.SendInitTrackingArea(
            ObjectiveCMessages.Send(CocoaFrameworks.Class("NSTrackingArea"u8).AsObject, CocoaSelectors.Alloc).ToPointer(),
            CocoaSelectors.InitTrackingArea.ToPointer(),
            default,
            (nuint)(CocoaTrackingAreaOptions.MouseEnteredAndExited | CocoaTrackingAreaOptions.ActiveAlways | CocoaTrackingAreaOptions.InVisibleRect),
            view.ToPointer(),
            0));

    /// <summary>Makes the application defined event that wakes the window.</summary>
    /// <returns>The autoreleased event, or none.</returns>
    internal static ObjectiveCObject MakeWakeEvent() =>
        new(NativeMethods.SendOtherEvent(
            CocoaFrameworks.Class("NSEvent"u8).ToPointer(),
            CocoaSelectors.OtherEvent.ToPointer(),
            (nuint)CocoaEventType.ApplicationDefined,
            default,
            0,
            0,
            0,
            0,
            0,
            0,
            0));

    /// <summary>Gets the general pasteboard, which AppKit keeps.</summary>
    /// <returns>The pasteboard.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ObjectiveCObject GeneralPasteboard() =>
        ObjectiveCMessages.Send(CocoaFrameworks.Class("NSPasteboard"u8).AsObject, CocoaSelectors.GeneralPasteboard);

    /// <summary>Reads an event's button number.</summary>
    /// <param name="cocoaEvent">The event.</param>
    /// <returns>The button number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static nint ButtonNumberOf(ObjectiveCObject cocoaEvent) => ObjectiveCMessages.SendInteger(cocoaEvent, CocoaSelectors.ButtonNumber);
}
