// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>A layer Metal draws to.</summary>
internal sealed class CAMetalLayer : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="CAMetalLayer"/> class as <c>[[CAMetalLayer alloc] init]</c> does.</summary>
    internal CAMetalLayer() => _reference = NativeObjects.New("CAMetalLayer"u8);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
