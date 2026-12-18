// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Testing.Cocoa;

/// <summary>A Core Animation layer.</summary>
internal sealed class CALayer : INativeObject
{
    /// <summary>The hold on the object, or none for <c>nil</c>.</summary>
    private readonly ObjectiveCReference? _reference;

    /// <summary>Initializes a new instance of the <see cref="CALayer"/> class as <c>[[CALayer alloc] init]</c> does.</summary>
    internal CALayer() => _reference = NativeObjects.New("CALayer"u8);

    /// <inheritdoc/>
    public ObjectiveCObject Object => ObjectiveCReference.ObjectOf(_reference);

    /// <inheritdoc/>
    public void Dispose() => _reference?.Dispose();
}
