// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>A plain <c>NSObject</c>.</summary>
internal sealed class NSObject : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="NSObject"/> class as <c>[[NSObject alloc] init]</c> does.</summary>
    internal NSObject() => _reference = NativeObjects.New("NSObject"u8);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
