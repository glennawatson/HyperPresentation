// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSMenu</c>.</summary>
internal sealed class NSMenu : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSMenu"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSMenu(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <summary>Initializes a new instance of the <see cref="NSMenu"/> class as <c>[[NSMenu alloc] init]</c> does.</summary>
    internal NSMenu() => _reference = NativeObjects.New("NSMenu"u8);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets how many items the menu holds.</summary>
    internal nint Count => ObjectiveCMessages.SendInteger(Object, NativeObjects.Selector("numberOfItems"u8));

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Gets an item.</summary>
    /// <param name="index">Its place.</param>
    /// <returns>The item.</returns>
    internal NSMenuItem ItemAt(nint index) => new(ObjectiveCMessages.Send(Object, NativeObjects.Selector("itemAtIndex:"u8), (nuint)index));

    /// <summary>Chooses an item as a click does.</summary>
    /// <param name="index">Its place.</param>
    internal void PerformActionForItem(nint index) =>
        ObjectiveCMessages.SendVoid(Object, NativeObjects.Selector("performActionForItemAtIndex:"u8), index);
}
