// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>
/// A tile whose pixels the renderer writes on any thread and the render thread uploads to a GPU image when they changed. The tile can be
/// disposed on any thread: its GPU objects then go to the retired queue for the render thread to free, and the render thread does not
/// upload it or draw it again. GPU objects belong to the backend that uploaded them, so another backend, such as the one that replaces
/// it when a window reconnects, uploads the tile again.
/// </summary>
[DebuggerDisplay("VulkanTileSurface: {Width} x {Height}")]
public sealed class VulkanTileSurface : IPixelBackedSurface
{
    /// <summary>The pixels, written by the renderer.</summary>
    private readonly CpuPixelSurface _pixels;

    /// <summary>The queue the render thread empties to free GPU objects of disposed tiles, because they may still be in use.</summary>
    private readonly ConcurrentQueue<VulkanRetired> _retired;

    /// <summary>The GPU image and descriptor sets, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    private TileResources? _resources;

    /// <summary>Initializes a new instance of the <see cref="VulkanTileSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="retired">The queue of GPU objects to free.</param>
    public VulkanTileSurface(int width, int height, ConcurrentQueue<VulkanRetired> retired)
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

    /// <summary>Gets the GPU image, or <see langword="null"/> before the first upload and after the tile is disposed.</summary>
    public VulkanImage? Image => Volatile.Read(ref _resources)?.Image;

    /// <summary>Gets the descriptor set that samples the image with the nearest filter, or zero before the first upload and after the tile is disposed.</summary>
    public ulong NearestSet => Volatile.Read(ref _resources)?.NearestSet ?? 0;

    /// <summary>Gets the descriptor set that samples the image with the linear filter, or zero before the first upload and after the tile is disposed.</summary>
    public ulong LinearSet => Volatile.Read(ref _resources)?.LinearSet ?? 0;

    /// <summary>Gets or sets a value indicating whether the image has never been written, so its first upload starts from an undefined layout. Only the render thread sets it.</summary>
    public bool IsFirstUpload { get; set; }

    /// <summary>Gets a value indicating whether the tile is disposed, so it has no pixels and no GPU objects any more.</summary>
    public bool IsDisposed => _pixels.IsGone;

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

    /// <summary>Gives the GPU objects the render thread made to the tile.</summary>
    /// <param name="image">The GPU image.</param>
    /// <param name="nearestSet">The descriptor set that samples the image with the nearest filter.</param>
    /// <param name="linearSet">The descriptor set that samples the image with the linear filter.</param>
    /// <returns>
    /// <see langword="true"/> when the tile keeps them; <see langword="false"/> when the tile was disposed meanwhile, in which case they are
    /// already on the retired queue.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAttach(VulkanImage image, ulong nearestSet, ulong linearSet) => TryAttach(image, nearestSet, linearSet, _retired);

    /// <summary>Gives the GPU objects a render thread made to the tile, retiring any another backend made.</summary>
    /// <param name="image">The GPU image.</param>
    /// <param name="nearestSet">The descriptor set that samples the image with the nearest filter.</param>
    /// <param name="linearSet">The descriptor set that samples the image with the linear filter.</param>
    /// <param name="retired">The queue of the backend that made them, which alone can free them.</param>
    /// <returns><see langword="true"/> when the tile keeps them; <see langword="false"/> when the tile was disposed meanwhile.</returns>
    public bool TryAttach(VulkanImage image, ulong nearestSet, ulong linearSet, ConcurrentQueue<VulkanRetired> retired)
    {
        // The exchange is a full barrier, so the disposed check below cannot move before the store.
        Retire(Interlocked.Exchange(ref _resources, new(image, nearestSet, linearSet, retired)));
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
        // The pixels go first: GPU objects being attached on the render thread see the tile is disposed after they are stored, so
        // whichever of the two threads reads them second is the one that retires them.
        _pixels.Dispose();
        Retire(Interlocked.Exchange(ref _resources, null));
    }

    /// <summary>Gets whether the backend with a retired queue made the tile\x27s GPU objects.</summary>
    /// <param name="retired">The backend\x27s queue.</param>
    /// <returns><see langword="true"/> when it can draw them.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsUploadedBy(ConcurrentQueue<VulkanRetired> retired) => Volatile.Read(ref _resources)?.Retired == retired;

    /// <summary>Puts GPU objects taken from the tile on their backend\x27s retired queue. Each was taken by an exchange, so it goes once.</summary>
    /// <param name="resources">The objects, or <see langword="null"/>.</param>
    private static void Retire(TileResources? resources)
    {
        if (resources is not null)
        {
            resources.Retired.Enqueue(new(resources.Image, resources.NearestSet, resources.LinearSet));
        }
    }

    /// <summary>The GPU objects of a tile, which change together so the tile always shows one consistent set.</summary>
    /// <param name="Image">The GPU image.</param>
    /// <param name="NearestSet">The descriptor set that samples the image with the nearest filter.</param>
    /// <param name="LinearSet">The descriptor set that samples the image with the linear filter.</param>
    /// <param name="Retired">The queue of the backend that made them.</param>
    private sealed record TileResources(VulkanImage Image, ulong NearestSet, ulong LinearSet, ConcurrentQueue<VulkanRetired> Retired);
}
