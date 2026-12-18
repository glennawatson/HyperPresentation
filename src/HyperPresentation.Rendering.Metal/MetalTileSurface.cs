// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Metal.ObjectiveC;

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// A tile whose pixels the renderer writes on any thread and the render thread uploads to a texture when they changed. The tile can be
/// disposed on any thread: its texture then goes to the retired queue for the render thread to release, and the render thread does not
/// upload it or draw it again.
/// </summary>
[DebuggerDisplay("MetalTileSurface: {Width} x {Height}")]
public sealed class MetalTileSurface : IPixelBackedSurface, ITextureOwner<ObjectiveCReference>, ITextureOwner<MetalUpload>
{
    /// <summary>The pixels, written by the renderer.</summary>
    private readonly CpuPixelSurface _pixels;

    /// <summary>The queue the render thread empties to release the textures of disposed tiles, because a frame may still use them.</summary>
    private readonly ConcurrentQueue<ObjectiveCReference> _retired;

    /// <summary>The texture, or <see langword="null"/>.</summary>
    private MetalUpload? _upload;

    /// <summary>Initializes a new instance of the <see cref="MetalTileSurface"/> class.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="retired">The queue of textures to release.</param>
    public MetalTileSurface(int width, int height, ConcurrentQueue<ObjectiveCReference> retired)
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
    public ObjectiveCReference? Texture => Volatile.Read(ref _upload)?.Texture;

    /// <summary>Gets a value indicating whether the tile is disposed, so it has no pixels and no texture any more.</summary>
    public bool IsDisposed => _pixels.IsGone;

    /// <summary>Gets the pixels. They are valid until the tile is disposed; use <see cref="TryLease"/> to read them from a thread other than the one that disposes the tile.</summary>
    /// <exception cref="ObjectDisposedException">The tile is disposed.</exception>
    public ReadOnlySpan<byte> Pixels => _pixels.Pixels;

    /// <summary>Gets the bytes per line of the pixels.</summary>
    public int Stride => _pixels.Stride;

    /// <summary>
    /// Gets or sets the serial of the last frame that drew the tile, so an upload can wait until the GPU is done with the texture
    /// (see <see cref="FrameRing"/>). Only the render thread uses it.
    /// </summary>
    public long LastUsedSerial { get; set; }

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

    /// <summary>Gives the tile the texture the render thread made.</summary>
    /// <param name="texture">The texture.</param>
    /// <returns><see langword="true"/> when the tile keeps it; <see langword="false"/> when the tile was disposed meanwhile, in which case it is already on the retired queue.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryAttach(ObjectiveCReference texture) => TryAttach(texture, _retired);

    /// <summary>Gives the texture a render thread made to the tile, retiring any another backend made.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="retired">The queue of the backend that made it.</param>
    /// <returns><see langword="true"/> when the tile keeps it; <see langword="false"/> when the tile was disposed meanwhile.</returns>
    public bool TryAttach(ObjectiveCReference texture, ConcurrentQueue<ObjectiveCReference> retired)
    {
        var current = Volatile.Read(ref _upload);
        var upload = current is not null && ReferenceEquals(current.Texture, texture) ? current : new(texture, retired);
        return TextureHandoff.TryAttach(ref _upload, upload, this);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // The pixels go first: a texture being attached on the render thread sees the tile is disposed after it stores the texture,
        // so whichever of the two threads reads the texture second is the one that retires it.
        _pixels.Dispose();
        TextureHandoff.Retire(ref _upload, this);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void ITextureOwner<ObjectiveCReference>.Retire(ObjectiveCReference texture) => _retired.Enqueue(texture);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    void ITextureOwner<MetalUpload>.Retire(MetalUpload texture) => texture.Retired.Enqueue(texture.Texture);

    /// <summary>Gets whether the backend with a retired queue made the tile's texture.</summary>
    /// <param name="retired">The backend's queue.</param>
    /// <returns><see langword="true"/> when it can draw it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsUploadedBy(ConcurrentQueue<ObjectiveCReference> retired) => Volatile.Read(ref _upload)?.Retired == retired;
}
