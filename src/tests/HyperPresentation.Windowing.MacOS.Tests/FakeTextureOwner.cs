// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Metal;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A stand-in tile that records the textures it was told to retire.</summary>
internal sealed class FakeTextureOwner : ITextureOwner<FakeTexture>
{
    /// <summary>The retired textures, which another thread may add to.</summary>
    private readonly List<FakeTexture> _retired = [];

    /// <summary>One once the tile is disposed.</summary>
    private int _disposed;

    /// <inheritdoc/>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets the number of textures retired.</summary>
    internal int RetiredCount
    {
        get
        {
            lock (_retired)
            {
                return _retired.Count;
            }
        }
    }

    /// <inheritdoc/>
    public void Retire(FakeTexture texture)
    {
        lock (_retired)
        {
            _retired.Add(texture);
        }
    }

    /// <summary>Tells whether a texture was retired.</summary>
    /// <param name="texture">The texture.</param>
    /// <returns><see langword="true"/> when it was retired at least once.</returns>
    internal bool WasRetired(FakeTexture texture)
    {
        lock (_retired)
        {
            return _retired.Contains(texture);
        }
    }

    /// <summary>Marks the tile disposed.</summary>
    internal void MarkDisposed() => Volatile.Write(ref _disposed, 1);
}
