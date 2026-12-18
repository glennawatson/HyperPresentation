// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// Passes a texture between the render thread, which makes it, and whichever thread disposes the tile, so exactly one of them
/// retires it: a texture is never kept by a disposed tile and never retired twice.
/// </summary>
public static class TextureHandoff
{
    /// <summary>Gives the tile the texture the render thread made.</summary>
    /// <typeparam name="TTexture">The type of the texture.</typeparam>
    /// <typeparam name="TOwner">The type of the tile.</typeparam>
    /// <param name="slot">The tile's texture field.</param>
    /// <param name="texture">The texture.</param>
    /// <param name="owner">The tile.</param>
    /// <returns><see langword="true"/> when the tile keeps the texture; <see langword="false"/> when the tile was disposed, in which case the texture is retired.</returns>
    public static bool TryAttach<TTexture, TOwner>(ref TTexture? slot, TTexture texture, TOwner owner)
        where TTexture : class
        where TOwner : class, ITextureOwner<TTexture>
    {
        // The exchange is a full barrier, so the disposed check below cannot move before the store. The disposing thread marks the
        // tile disposed before it empties the slot, so whichever thread reads the slot second is the one that retires the texture.
        var previous = Interlocked.Exchange(ref slot, texture);
        if (previous is not null && !ReferenceEquals(previous, texture))
        {
            owner.Retire(previous);
        }

        if (!owner.IsDisposed)
        {
            return true;
        }

        Retire(ref slot, owner);
        return false;
    }

    /// <summary>Hands the tile's texture, if it has one, to <see cref="ITextureOwner{TTexture}.Retire"/>. Safe from any thread, and gives a texture over once.</summary>
    /// <typeparam name="TTexture">The type of the texture.</typeparam>
    /// <typeparam name="TOwner">The type of the tile.</typeparam>
    /// <param name="slot">The tile's texture field.</param>
    /// <param name="owner">The tile.</param>
    public static void Retire<TTexture, TOwner>(ref TTexture? slot, TOwner owner)
        where TTexture : class
        where TOwner : class, ITextureOwner<TTexture>
    {
        var texture = Interlocked.Exchange(ref slot, null);
        if (texture is not null)
        {
            owner.Retire(texture);
        }
    }
}
