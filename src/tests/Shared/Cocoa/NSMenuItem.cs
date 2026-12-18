// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSMenuItem</c>.</summary>
internal sealed class NSMenuItem : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSMenuItem"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSMenuItem(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <summary>Initializes a new instance of the <see cref="NSMenuItem"/> class as <c>[[NSMenuItem alloc] init]</c> does.</summary>
    internal NSMenuItem() => _reference = NativeObjects.New("NSMenuItem"u8);

    /// <summary>Initializes a new instance of the <see cref="NSMenuItem"/> class with the number it is told apart by.</summary>
    /// <param name="tag">The number.</param>
    internal NSMenuItem(nint tag)
        : this() =>
        ObjectiveCMessages.SendVoid(Object, NativeObjects.Selector("setTag:"u8), tag);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets the menu the item opens.</summary>
    internal NSMenu? Submenu
    {
        get
        {
            var menu = ObjectiveCMessages.Send(Object, NativeObjects.Selector("submenu"u8));
            return menu.IsNone ? null : new(menu);
        }
    }

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
