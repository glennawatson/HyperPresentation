// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Direct3D.Interop;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>
/// A tile whose pixels the renderer writes on any thread and the render thread uploads to a texture when they changed. The tile can be
/// disposed on any thread: its texture then goes to the retired queue for the render thread to release, and the render thread does not
/// upload it or draw it again.
/// </summary>
[DebuggerDisplay("Direct3D12TileSurface: {Width} x {Height}")]
public sealed class Direct3D12TileSurface : IPixelBackedSurface
{
    /// <summary>The pixels, written by the renderer.</summary>
    private readonly CpuPixelSurface _pixels;

    /// <summary>The queue the render thread empties to release the GPU textures of disposed tiles, because a frame may still use them.</summary>
    private readonly ConcurrentQueue<Direct3D12Retired> _retired;

    /// <summary>The ID3D12Resource, or <see langword="null"/>.</summary>
    private TileResources? _resources;

    /// <summary>Initializes a new instance of the <see cref="Direct3D12TileSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="retired">The queue of GPU textures to release.</param>
    public Direct3D12TileSurface(int width, int height, ConcurrentQueue<Direct3D12Retired> retired)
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

    /// <summary>Gets a value indicating whether the tile is disposed, so it has no pixels and no texture any more.</summary>
    public bool IsDisposed => _pixels.IsGone;

    /// <summary>Gets the bytes per line of the pixels.</summary>
    public int Stride => _pixels.Stride;

    /// <summary>
    /// Gets a value indicating whether the frame being drawn sized the upload buffer for this tile and has yet to copy it. Only
    /// the render thread sets it.
    /// </summary>
    public bool UploadPending { get; internal set; }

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
    /// <param name="texture">The ID3D12Resource.</param>
    /// <returns><see langword="true"/> when the tile keeps it; <see langword="false"/> when the tile was disposed meanwhile, in which case it is already on the retired queue.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAttach(Direct3DObjectHandle texture) => TryAttach(texture, _retired);

    /// <summary>Gives the texture a render thread made to the tile, retiring any another backend made.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="retired">The queue of the backend that made it.</param>
    /// <returns><see langword="true"/> when the tile keeps it; <see langword="false"/> when the tile was disposed meanwhile.</returns>
    public bool TryAttach(Direct3DObjectHandle texture, ConcurrentQueue<Direct3D12Retired> retired)
    {
        // The exchange is a full barrier, so the disposed check below cannot move before the store.
        var previous = Interlocked.Exchange(ref _resources, new(texture, retired));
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
        // The pixels go first: a texture being attached on the render thread sees the tile is disposed after it stores the handle, so
        // whichever of the two threads reads the handle second is the one that retires it.
        _pixels.Dispose();
        Retire(Interlocked.Exchange(ref _resources, null));
    }

    /// <summary>Gets whether the backend with a retired queue made the tile's GPU objects.</summary>
    /// <param name="retired">The backend's queue.</param>
    /// <returns><see langword="true"/> when it can draw them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsUploadedBy(ConcurrentQueue<Direct3D12Retired> retired) => Volatile.Read(ref _resources)?.Retired == retired;

    /// <summary>Puts GPU objects taken from the tile on their backend's retired queue. Each was taken by an exchange, so it goes once.</summary>
    /// <param name="resources">The objects, or <see langword="null"/>.</param>
    private static void Retire(TileResources? resources)
    {
        if (resources is not null)
        {
            resources.Retired.Enqueue(new(resources.Texture));
        }
    }

    /// <summary>The GPU objects of a tile, which change together so the tile always shows one consistent set.</summary>
    /// <param name="Texture">The texture.</param>
    /// <param name="Retired">The queue of the backend that made them.</param>
    private sealed record TileResources(Direct3DObjectHandle Texture, ConcurrentQueue<Direct3D12Retired> Retired);
}
