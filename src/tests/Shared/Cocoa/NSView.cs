// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSView</c>.</summary>
internal sealed class NSView : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSView"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSView(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <summary>Initializes a new instance of the <see cref="NSView"/> class as <c>[[NSView alloc] init]</c> does.</summary>
    internal NSView() => _reference = NativeObjects.New("NSView"u8);

    /// <summary>Initializes a new instance of the <see cref="NSView"/> class with a frame.</summary>
    /// <param name="frame">The frame.</param>
    internal NSView(in CGRect frame) =>
        _reference = ObjectiveCReference.Adopt(
            NativeObjects.Holds,
            NativeMethods.SendFrame(NativeObjects.Allocate("NSView"u8).ToPointer(), NativeObjects.Selector("initWithFrame:"u8).ToPointer(), frame));

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets what a screen reader calls the view.</summary>
    internal string? AccessibilityLabel => NativeObjects.Text(Object, "accessibilityLabel"u8);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
