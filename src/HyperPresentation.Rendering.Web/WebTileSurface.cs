// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// A tile whose pixels the renderer writes and the backend uploads to a texture when they changed. A disposed tile leaves its
/// texture on the retired queue for the backend to release at its next frame, because a frame being drawn may still use it.
/// </summary>
[DebuggerDisplay("WebTileSurface: {Width} x {Height}")]
public sealed class WebTileSurface : IPixelBackedSurface
{
    /// <summary>The pixels, written by the renderer.</summary>
    private readonly CpuPixelSurface _pixels;

    /// <summary>The texture, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    private WebTileTexture? _texture;

    /// <summary>Initializes a new instance of the <see cref="WebTileSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    public WebTileSurface(int width, int height) => _pixels = new(width, height);

    /// <inheritdoc/>
    CpuPixelSurface IPixelBackedSurface.PixelStore => _pixels;

    /// <inheritdoc/>
    public int Width => _pixels.Width;

    /// <inheritdoc/>
    public int Height => _pixels.Height;

    /// <inheritdoc/>
    public long ByteSize => _pixels.ByteSize;

    /// <summary>Gets the texture's number, or <see cref="QuadTextures.White"/> before the first upload and after the tile is disposed.</summary>
    public int Texture => Volatile.Read(ref _texture)?.Id ?? QuadTextures.White;

    /// <summary>Gets a value indicating whether the tile is disposed, so it has no pixels and no texture any more.</summary>
    public bool IsDisposed => _pixels.IsGone;

    /// <summary>Gets the bytes per line of the pixels.</summary>
    public int Stride => _pixels.Stride;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => _pixels.Write(in state, writer);

    /// <summary>Takes the dirty flag, so the caller uploads once per change.</summary>
    /// <returns><see langword="true"/> when the pixels changed since the last call.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TakeDirty() => _pixels.TakeDirty();

    /// <summary>Takes a lease on the pixels, which keeps them out of the pool until <see cref="EndLease"/> even if the tile is disposed meanwhile.</summary>
    /// <param name="pixels">Receives the pixels when the lease was given.</param>
    /// <returns><see langword="true"/> when the lease was given, which the caller must end; <see langword="false"/> when the tile is disposed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryLease(out ReadOnlySpan<byte> pixels) => _pixels.TryLease(out pixels);

    /// <summary>Ends a lease given by <see cref="TryLease"/>.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void EndLease() => _pixels.EndLease();

    /// <summary>Gives the tile the texture a backend made for it, retiring any another backend made.</summary>
    /// <param name="texture">The texture's number.</param>
    /// <param name="retired">The queue of the backend that made it.</param>
    /// <returns><see langword="true"/> when the tile keeps it; <see langword="false"/> when the tile was disposed meanwhile, in which case it is already on the retired queue.</returns>
    public bool TryAttach(int texture, ConcurrentQueue<int> retired)
    {
        ArgumentNullException.ThrowIfNull(retired);

        // The exchange is a full barrier, so the disposed check below cannot move before the store.
        Retire(Interlocked.Exchange(ref _texture, new(texture, retired)));
        if (!IsDisposed)
        {
            return true;
        }

        Retire(Interlocked.Exchange(ref _texture, null));
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The pixels go first: a texture being attached sees the tile is disposed after it stores the number, so whichever of the two
        // reads the number second is the one that retires it.
        _pixels.Dispose();
        Retire(Interlocked.Exchange(ref _texture, null));
    }

    /// <summary>Gets whether the backend with a retired queue made the tile's texture.</summary>
    /// <param name="retired">The backend's queue.</param>
    /// <returns><see langword="true"/> when it can draw the texture.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsUploadedBy(ConcurrentQueue<int> retired) => ReferenceEquals(Volatile.Read(ref _texture)?.Retired, retired);

    /// <summary>Puts a texture taken from the tile on its backend's retired queue. Each was taken by an exchange, so it goes once.</summary>
    /// <param name="texture">The texture, or <see langword="null"/>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Retire(WebTileTexture? texture) => texture?.Retired.Enqueue(texture.Id);
}
