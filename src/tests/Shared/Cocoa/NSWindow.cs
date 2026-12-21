// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSWindow</c> the application holds.</summary>
internal sealed class NSWindow : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSWindow"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSWindow(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets the number AppKit uses to route events to this window.</summary>
    internal nint WindowNumber => ObjectiveCMessages.SendInteger(Object, NativeObjects.Selector("windowNumber"u8));

    /// <summary>Gets the view that fills the window.</summary>
    internal NSView? ContentView
    {
        get
        {
            var view = ObjectiveCMessages.Send(Object, NativeObjects.Selector("contentView"u8));
            return view.IsNone ? null : new(view);
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Takes the window off the screen, as <c>orderOut:</c> with no sender does.</summary>
    internal void OrderOut() => ObjectiveCMessages.SendVoid(Object, NativeObjects.Selector("orderOut:"u8), ObjectiveCObject.None);
}
