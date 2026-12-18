// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSImage</c>.</summary>
internal sealed class NSImage : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSImage"/> class from a file.</summary>
    /// <param name="path">The file.</param>
    internal NSImage(string path)
    {
        using NSString text = new(path);
        var made = ObjectiveCMessages.Send(NativeObjects.Allocate("NSImage"u8), NativeObjects.Selector("initWithContentsOfFile:"u8), text.Object);
        _reference = ObjectiveCReference.Adopt(NativeObjects.Holds, made.ToPointer());
    }

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <summary>Gets a value indicating whether AppKit read the image.</summary>
    internal bool IsValid => !Object.IsNone && ObjectiveCMessages.SendBoolean(Object, NativeObjects.Selector("isValid"u8));

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
