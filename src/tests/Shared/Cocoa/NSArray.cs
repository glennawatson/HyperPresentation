// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>An <c>NSArray</c>.</summary>
internal sealed class NSArray : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSArray"/> class over an object the caller was not given to own.</summary>
    /// <param name="value">The object.</param>
    internal NSArray(ObjectiveCObject value) => _reference = ObjectiveCReference.Keep(NativeObjects.Holds, value.ToPointer());

    /// <summary>Initializes a new instance of the <see cref="NSArray"/> class as <c>[[NSArray alloc] init]</c> does.</summary>
    internal NSArray() => _reference = NativeObjects.New("NSArray"u8);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();

    /// <summary>Makes an array of objects.</summary>
    /// <param name="objects">The objects.</param>
    /// <returns>The array.</returns>
    internal static NSArray FromNSObjects(params INativeObject[] objects) =>
        new(new(NativeMethods.SendObjects(
            NativeObjects.Class("NSArray"u8).ToPointer(),
            NativeObjects.Selector("arrayWithObjects:count:"u8).ToPointer(),
            Array.ConvertAll(objects, static item => item.Object.ToPointer()),
            (nuint)objects.Length)));
}
