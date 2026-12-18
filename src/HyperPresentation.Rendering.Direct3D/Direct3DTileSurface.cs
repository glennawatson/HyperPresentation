// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>
/// A tile whose pixels the renderer writes on any thread and the render thread uploads to a texture when they changed. The tile can be
/// disposed on any thread: its GPU objects then go to the retired queue for the render thread to release, and the render thread does not
/// upload it or draw it again.
/// </summary>
[DebuggerDisplay("Direct3DTileSurface: {Width} x {Height}")]
public sealed class Direct3DTileSurface : IPixelBackedSurface
{
    /// <summary>The pixels, written by the renderer.</summary>
    private readonly CpuPixelSurface _pixels;

    /// <summary>The queue the render thread empties to release the GPU objects of disposed tiles, because a frame may still use them.</summary>
    private readonly ConcurrentQueue<Direct3DRetired> _retired;

    /// <summary>The GPU objects, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    private TileResources? _resources;

    /// <summary>Initializes a new instance of the <see cref="Direct3DTileSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="retired">The queue of GPU objects to release.</param>
    public Direct3DTileSurface(int width, int height, ConcurrentQueue<Direct3DRetired> retired)
    {
        _pixels = new(width, height);
        _retired = retired;
    }

    /// <inheritdoc/>
    CpuPixelSurface IPixelBackedSurface.PixelStore => _pixels;

    /// <inheritdoc/>
    public int Width => _pixels.Width;

    /// <inheritdoc/>
    public int Height => _pixels.Height;

    /// <inheritdoc/>
    public long ByteSize => _pixels.ByteSize;

    /// <summary>Gets the texture, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    public Direct3DObjectHandle? Texture => Volatile.Read(ref _resources)?.Texture;

    /// <summary>Gets the view shaders sample the texture through, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    public Direct3DObjectHandle? View => Volatile.Read(ref _resources)?.View;

    /// <summary>Gets a value indicating whether the tile is disposed, so it has no pixels and no GPU objects any more.</summary>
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

    /// <summary>Gives the texture the render thread made to the tile.</summary>
    /// <param name="texture">The ID3D11Texture2D.</param>
    /// <param name="view">The ID3D11ShaderResourceView of the texture.</param>
    /// <returns>
    /// <see langword="true"/> when the tile keeps them; <see langword="false"/> when the tile was disposed meanwhile, in which case they are
    /// already on the retired queue.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAttach(Direct3DObjectHandle texture, Direct3DObjectHandle view) => TryAttach(texture, view, _retired);

    /// <summary>Gives the GPU objects a render thread made to the tile, retiring any another backend made.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="view">The shader view of the texture.</param>
    /// <param name="retired">The queue of the backend that made them.</param>
    /// <returns><see langword="true"/> when the tile keeps them; <see langword="false"/> when the tile was disposed meanwhile.</returns>
    public bool TryAttach(Direct3DObjectHandle texture, Direct3DObjectHandle view, ConcurrentQueue<Direct3DRetired> retired)
    {
        // The exchange is a full barrier, so the disposed check below cannot move before the store.
        var previous = Interlocked.Exchange(ref _resources, new(texture, view, retired));
        if (previous is not null && !ReferenceEquals(previous.Texture, texture))
        {
            Retire(previous);
        }

        if (!IsDisposed)
        {
            return true;
        }

        Retire(Interlocked.Exchange(ref _resources, null));
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The pixels go first: a texture being attached on the render thread sees the tile is disposed after it stores the handles, so
        // whichever of the two threads reads the handles second is the one that retires them.
        _pixels.Dispose();
        Retire(Interlocked.Exchange(ref _resources, null));
    }

    /// <summary>Gets whether the backend with a retired queue made the tile's GPU objects.</summary>
    /// <param name="retired">The backend's queue.</param>
    /// <returns><see langword="true"/> when it can draw them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsUploadedBy(ConcurrentQueue<Direct3DRetired> retired) => Volatile.Read(ref _resources)?.Retired == retired;

    /// <summary>Puts GPU objects taken from the tile on their backend's retired queue. Each was taken by an exchange, so it goes once.</summary>
    /// <param name="resources">The objects, or <see langword="null"/>.</param>
    private static void Retire(TileResources? resources)
    {
        if (resources is not null)
        {
            resources.Retired.Enqueue(new(Direct3DObjectHandle.OrNone(resources.Texture), Direct3DObjectHandle.OrNone(resources.View)));
        }
    }

    /// <summary>The GPU objects of a tile, which change together so the tile always shows one consistent set.</summary>
    /// <param name="Texture">The texture.</param>
    /// <param name="View">The shader view of the texture.</param>
    /// <param name="Retired">The queue of the backend that made them.</param>
    private sealed record TileResources(Direct3DObjectHandle Texture, Direct3DObjectHandle View, ConcurrentQueue<Direct3DRetired> Retired);
}
