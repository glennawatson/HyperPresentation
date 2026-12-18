// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>The tile side of <see cref="TextureHandoff"/>: whether the tile is gone, and where a texture it no longer keeps goes.</summary>
/// <typeparam name="TTexture">The type of the texture.</typeparam>
public interface ITextureOwner<in TTexture>
    where TTexture : class
{
    /// <summary>Gets a value indicating whether the tile is disposed.</summary>
    bool IsDisposed { get; }

    /// <summary>Hands over a texture the tile does not keep, for the render thread to release.</summary>
    /// <param name="texture">The texture.</param>
    void Retire(TTexture texture);
}
