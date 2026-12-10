// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.CocoaWindowRun.Events;

/// <summary>
/// The Objective-C and Core Graphics calls the run program needs to make events the window can be tested with, and to end a modal
/// panel from outside. The platform layer itself has no use for them.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>The Objective-C runtime library.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>The Core Graphics framework.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>Sends <c>mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:</c>.</summary>
    /// <param name="receiver">The NSEvent class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">The location in the window, in points from its bottom left.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="windowNumber">The window number.</param>
    /// <param name="context">The graphics context, or 0.</param>
    /// <param name="eventNumber">The event number.</param>
    /// <param name="clickCount">The click count.</param>
    /// <param name="pressure">The pressure.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendMouseEvent(
        nint receiver,
        nint selector,
        nuint type,
        CocoaPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        nint eventNumber,
        nint clickCount,
        float pressure);

    /// <summary>Sends <c>enterExitEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:trackingNumber:userData:</c>.</summary>
    /// <param name="receiver">The NSEvent class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">The location in the window.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="windowNumber">The window number.</param>
    /// <param name="context">The graphics context, or 0.</param>
    /// <param name="eventNumber">The event number.</param>
    /// <param name="trackingNumber">The tracking area's number.</param>
    /// <param name="userData">The tracking area's user data.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendEnterExitEvent(
        nint receiver,
        nint selector,
        nuint type,
        CocoaPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        nint eventNumber,
        nint trackingNumber,
        nint userData);

    /// <summary>Sends <c>keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:</c>.</summary>
    /// <param name="receiver">The NSEvent class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">The location in the window.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">The time of the event.</param>
    /// <param name="windowNumber">The window number.</param>
    /// <param name="context">The graphics context, or 0.</param>
    /// <param name="characters">The characters typed, as an NSString.</param>
    /// <param name="unmodified">The characters typed without modifiers, as an NSString.</param>
    /// <param name="repeat">Nonzero for a key repeat.</param>
    /// <param name="keyCode">The virtual key code.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial nint SendKeyEvent(
        nint receiver,
        nint selector,
        nuint type,
        CocoaPoint location,
        nuint flags,
        double timestamp,
        nint windowNumber,
        nint context,
        nint characters,
        nint unmodified,
        byte repeat,
        ushort keyCode);

    /// <summary>Sends <c>performSelectorOnMainThread:withObject:waitUntilDone:modes:</c>, which another thread uses to reach the main thread's run loop, including while a panel is modal.</summary>
    /// <param name="receiver">The object that performs the selector.</param>
    /// <param name="selector">The <c>performSelectorOnMainThread:withObject:waitUntilDone:modes:</c> selector.</param>
    /// <param name="action">The selector to perform.</param>
    /// <param name="argument">The object passed to it.</param>
    /// <param name="wait">Nonzero to wait until it has run.</param>
    /// <param name="modes">An NSArray of run loop mode names.</param>
    [LibraryImport(ObjectiveC, EntryPoint = "objc_msgSend")]
    internal static partial void SendOnMainThread(nint receiver, nint selector, nint action, nint argument, byte wait, nint modes);

    /// <summary>Native <c>CGEventCreateScrollWheelEvent2</c>.</summary>
    /// <param name="source">The event source, or 0.</param>
    /// <param name="units">0 for pixels, 1 for lines.</param>
    /// <param name="wheelCount">How many wheel values follow that count.</param>
    /// <param name="vertical">The vertical movement.</param>
    /// <param name="horizontal">The horizontal movement.</param>
    /// <param name="third">The third axis, unused.</param>
    /// <returns>The CGEvent, which the caller releases.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGEventCreateScrollWheelEvent2")]
    internal static partial nint ScrollEvent(nint source, uint units, uint wheelCount, int vertical, int horizontal, int third);

    /// <summary>Native <c>CGEventCreateMouseEvent</c>, which can press any button, where an NSEvent can only press the middle one as "other".</summary>
    /// <param name="source">The event source, or 0.</param>
    /// <param name="type">The CGEventType.</param>
    /// <param name="location">The place on the screen, in points from its top left.</param>
    /// <param name="button">The button number, counted from 0 for the left button.</param>
    /// <returns>The CGEvent, which the caller releases.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGEventCreateMouseEvent")]
    internal static partial nint MouseEvent(nint source, uint type, CocoaPoint location, uint button);
}
