// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>
/// The system calls the tests make that the product's runtime layer has no signature for. Each import of <c>objc_msgSend</c> is cast
/// to the exact signature of the method it calls, as <c>objc/message.h</c> requires.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>The system library, which holds Grand Central Dispatch.</summary>
    internal const string SystemLibrary = "/usr/lib/libSystem.B.dylib";

    /// <summary>The Objective-C runtime.</summary>
    private const string ObjectiveC = "/usr/lib/libobjc.A.dylib";

    /// <summary>The Core Graphics framework.</summary>
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";

    /// <summary>The message function every method is sent through.</summary>
    private const string Send = "objc_msgSend";

    /// <summary>Native <c>initWithCharacters:length:</c>.</summary>
    /// <param name="receiver">The allocated string.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="characters">The UTF-16 text.</param>
    /// <param name="length">How many code units it has.</param>
    /// <returns>The string.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendCharacters(nint receiver, nint selector, ReadOnlySpan<ushort> characters, nuint length);

    /// <summary>Native <c>arrayWithObjects:count:</c>.</summary>
    /// <param name="receiver">The array class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="objects">The objects.</param>
    /// <param name="count">How many there are.</param>
    /// <returns>The autoreleased array.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendObjects(nint receiver, nint selector, ReadOnlySpan<nint> objects, nuint count);

    /// <summary>Native <c>initWithFrame:</c>.</summary>
    /// <param name="receiver">The allocated view.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="frame">The frame.</param>
    /// <returns>The view.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendFrame(nint receiver, nint selector, CGRect frame);

    /// <summary>Native <c>postEvent:atStart:</c>.</summary>
    /// <param name="receiver">The application.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="posted">The event.</param>
    /// <param name="atStart">Whether it goes to the front of the queue.</param>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial void SendPost(nint receiver, nint selector, nint posted, byte atStart);

    /// <summary>Native <c>sendAction:to:from:</c>.</summary>
    /// <param name="receiver">The application.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="action">The action's selector.</param>
    /// <param name="target">The target.</param>
    /// <param name="sender">The sender.</param>
    /// <returns>Non zero when the action was taken.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial byte SendAction(nint receiver, nint selector, nint action, nint target, nint sender);

    /// <summary>Native <c>keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:</c>.</summary>
    /// <param name="receiver">The event class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">When it happened.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="context">The graphics context, always none.</param>
    /// <param name="characters">The characters typed.</param>
    /// <param name="unmodified">The characters typed with no modifiers.</param>
    /// <param name="repeat">Whether the key repeats.</param>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendKeyEvent(
        nint receiver,
        nint selector,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint window,
        nint context,
        nint characters,
        nint unmodified,
        byte repeat,
        ushort keyCode);

    /// <summary>Native <c>mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:</c>.</summary>
    /// <param name="receiver">The event class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">When it happened.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="context">The graphics context, always none.</param>
    /// <param name="eventNumber">The event's number.</param>
    /// <param name="clickCount">How many clicks.</param>
    /// <param name="pressure">How hard.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendMouseEvent(
        nint receiver,
        nint selector,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint window,
        nint context,
        nint eventNumber,
        nint clickCount,
        float pressure);

    /// <summary>Native <c>enterExitEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:trackingNumber:userData:</c>.</summary>
    /// <param name="receiver">The event class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">When it happened.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="context">The graphics context, always none.</param>
    /// <param name="eventNumber">The event's number.</param>
    /// <param name="trackingNumber">The tracking area's number.</param>
    /// <param name="userData">The tracking area's data.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendEnterExitEvent(
        nint receiver,
        nint selector,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint window,
        nint context,
        nint eventNumber,
        nint trackingNumber,
        nint userData);

    /// <summary>Native <c>otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:</c>.</summary>
    /// <param name="receiver">The event class.</param>
    /// <param name="selector">The selector.</param>
    /// <param name="type">The event type.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="flags">The modifier flags.</param>
    /// <param name="timestamp">When it happened.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="context">The graphics context, always none.</param>
    /// <param name="subtype">The event's subtype.</param>
    /// <param name="first">The first data word.</param>
    /// <param name="second">The second data word.</param>
    /// <returns>The autoreleased event.</returns>
    [LibraryImport(ObjectiveC, EntryPoint = Send)]
    internal static partial nint SendOtherEvent(
        nint receiver,
        nint selector,
        nuint type,
        CGPoint location,
        nuint flags,
        double timestamp,
        nint window,
        nint context,
        short subtype,
        nint first,
        nint second);

    /// <summary>Native <c>CGEventCreateScrollWheelEvent2</c>, the form of the scroll call that takes a fixed number of wheels.</summary>
    /// <param name="source">The event source, or none.</param>
    /// <param name="units">Pixels or lines.</param>
    /// <param name="wheels">How many wheels are given.</param>
    /// <param name="first">The vertical amount.</param>
    /// <param name="second">The sideways amount.</param>
    /// <param name="third">The third wheel's amount.</param>
    /// <returns>The event, which the caller releases.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGEventCreateScrollWheelEvent2")]
    internal static partial nint CreateScrollEvent(nint source, uint units, uint wheels, int first, int second, int third);

    /// <summary>Native <c>CGEventCreateMouseEvent</c>.</summary>
    /// <param name="source">The event source, or none.</param>
    /// <param name="type">The event type.</param>
    /// <param name="position">Where the pointer is.</param>
    /// <param name="button">The button.</param>
    /// <returns>The event, which the caller releases.</returns>
    [LibraryImport(CoreGraphics, EntryPoint = "CGEventCreateMouseEvent")]
    internal static partial nint CreateMouseEvent(nint source, uint type, CGPoint position, uint button);

    /// <summary>Native <c>dispatch_async_f</c>.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="context">What the work is given.</param>
    /// <param name="work">The work.</param>
    [LibraryImport(SystemLibrary, EntryPoint = "dispatch_async_f")]
    internal static unsafe partial void DispatchAsync(nint queue, nint context, delegate* unmanaged<nint, void> work);
}
