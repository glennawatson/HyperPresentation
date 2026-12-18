// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSString</c>.</summary>
internal sealed class NSString : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSString"/> class.</summary>
    /// <param name="text">The text.</param>
    internal NSString(string text) =>
        _reference = ObjectiveCReference.Adopt(
            NativeObjects.Holds,
            NativeMethods.SendCharacters(
                NativeObjects.Allocate("NSString"u8).ToPointer(),
                NativeObjects.Selector("initWithCharacters:length:"u8).ToPointer(),
                MemoryMarshal.Cast<char, ushort>(text.AsSpan()),
                (nuint)text.Length));

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
