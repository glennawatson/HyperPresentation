// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSEvent</c> made by hand.</summary>
internal sealed class NSEvent : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSEvent"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSEvent(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Makes a key event.</summary>
    /// <param name="type">Key down or key up.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="flags">The modifier keys.</param>
    /// <param name="window">The window's number.</param>
    /// <param name="typed">The characters the key types.</param>
    /// <param name="keyCode">The key code.</param>
    /// <returns>The event.</returns>
    internal static NSEvent KeyEvent(NSEventType type, CGPoint location, NSEventModifierMask flags, nint window, string typed, ushort keyCode)
    {
        using NSString text = new(typed);
        return new(new(NativeMethods.SendKeyEvent(
            Events(),
            NativeObjects.Selector("keyEventWithType:location:modifierFlags:timestamp:windowNumber:context:characters:charactersIgnoringModifiers:isARepeat:keyCode:"u8).ToPointer(),
            (nuint)(long)type,
            location,
            (nuint)(long)flags,
            0,
            window,
            0,
            text.Object.ToPointer(),
            text.Object.ToPointer(),
            0,
            keyCode)));
    }

    /// <summary>Makes a mouse event of one click.</summary>
    /// <param name="type">The event type.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="window">The window's number.</param>
    /// <returns>The event.</returns>
    internal static NSEvent MouseEvent(NSEventType type, CGPoint location, nint window) =>
        new(new(NativeMethods.SendMouseEvent(
            Events(),
            NativeObjects.Selector("mouseEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:clickCount:pressure:"u8).ToPointer(),
            (nuint)(long)type,
            location,
            0,
            0,
            window,
            0,
            0,
            1,
            1F)));

    /// <summary>Makes the event of the pointer entering or leaving a tracking area.</summary>
    /// <param name="type">Entered or exited.</param>
    /// <param name="location">Where the pointer is.</param>
    /// <param name="window">The window's number.</param>
    /// <returns>The event.</returns>
    internal static NSEvent EnterExitEvent(NSEventType type, CGPoint location, nint window) =>
        new(new(NativeMethods.SendEnterExitEvent(
            Events(),
            NativeObjects.Selector("enterExitEventWithType:location:modifierFlags:timestamp:windowNumber:context:eventNumber:trackingNumber:userData:"u8).ToPointer(),
            (nuint)(long)type,
            location,
            0,
            0,
            window,
            0,
            0,
            1,
            0)));

    /// <summary>Makes an event of the kinds the system keeps for itself.</summary>
    /// <param name="type">The event type.</param>
    /// <param name="window">The window's number.</param>
    /// <returns>The event.</returns>
    internal static NSEvent OtherEvent(NSEventType type, nint window) =>
        new(new(NativeMethods.SendOtherEvent(
            Events(),
            NativeObjects.Selector("otherEventWithType:location:modifierFlags:timestamp:windowNumber:context:subtype:data1:data2:"u8).ToPointer(),
            (nuint)(long)type,
            default,
            0,
            0,
            window,
            0,
            0,
            0,
            0)));

    /// <summary>Makes the AppKit event of a Core Graphics event.</summary>
    /// <param name="core">The Core Graphics event.</param>
    /// <returns>The event.</returns>
    internal static NSEvent Create(CGEvent core) =>
        new(ObjectiveCMessages.Send(NativeObjects.Class("NSEvent"u8), NativeObjects.Selector("eventWithCGEvent:"u8), core.Object));

    /// <summary>Gets the class events are made by.</summary>
    /// <returns>The class's address.</returns>
    private static nint Events() => NativeObjects.Class("NSEvent"u8).ToPointer();
}
