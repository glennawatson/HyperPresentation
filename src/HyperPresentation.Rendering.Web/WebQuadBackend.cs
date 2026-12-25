// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// Draws frames on the GPU of a browser page through an <see cref="IQuadDevice"/>. A frame's quads are gathered into one vertex
/// array as they are asked for, then uploaded once and drawn in runs that share a texture. Every method runs on the page's thread.
/// </summary>
[DebuggerDisplay("WebQuadBackend: {Kind} {Size}")]
public sealed class WebQuadBackend : IRenderBackend, IQuadFrameTarget<WebTileSurface>
{
    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The textures of tiles that were disposed and wait for the next frame to release them.</summary>
    private readonly ConcurrentQueue<int> _retired = new();

    /// <summary>The quads of the current frame.</summary>
    private readonly QuadBatcher<WebTileSurface> _quads = new();

    /// <summary>The device.</summary>
    private readonly IQuadDevice _device;

    /// <summary>The pass handed out for every frame, so a frame allocates nothing. It is made on the first frame.</summary>
    private QuadFramePass<WebTileSurface>? _pass;

    /// <summary>One once the backend is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="WebQuadBackend"/> class.</summary>
    /// <param name="device">The device frames are drawn with, which the backend now owns.</param>
    public WebQuadBackend(IQuadDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        _device = device;

        // A device in a page fills glyph outlines with the page's own canvas; a recording device leaves it to the text code.
        Surfaces = new WebSurfaceFactory(device as ICoverageFiller);
    }

    /// <inheritdoc/>
    public RenderBackendKind Kind => _device.Kind;

    /// <inheritdoc/>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <inheritdoc/>
    public bool IsAlive => Volatile.Read(ref _disposed) == 0 && !_device.IsLost;

    /// <summary>Gets the current frame size in pixels.</summary>
    public SurfaceSize Size { get; private set; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    public QuadBatcher<WebTileSurface> Quads => _quads;

    /// <inheritdoc/>
    public void Resize(in SurfaceSize size)
    {
        ThrowIfDisposed();
        var taken = size.IsEmpty ? default : size;
        if (taken == Size)
        {
            return;
        }

        Size = taken;

        // Every call on a lost device fails, and the window keeps resizing while its owner makes a new backend.
        if (!taken.IsEmpty && !_device.IsLost)
        {
            _device.Resize(taken.Width, taken.Height);
        }
    }

    /// <inheritdoc/>
    public IFramePass BeginFrame()
    {
        // A lost device still hands out a pass, whose frames are dropped, so the render loop does not have to handle the loss.
        ThrowIfDisposed();
        _quads.Reset();
        return _pass ??= new(this);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // The device releases every texture it still holds with itself, so the retired ones need no call of their own.
        _retired.Clear();
        _device.Dispose();
    }

    /// <summary>Draws the gathered runs and finishes the frame.</summary>
    public void Present()
    {
        if (Size.IsEmpty || !IsAlive)
        {
            return;
        }

        ReleaseRetired();
        _quads.EndLayer();
        UploadTiles();
        _device.BeginFrame(_quads.Vertices);
        DrawBatches();
        _device.EndFrame();
    }

    /// <summary>Reads the frame just drawn as premultiplied BGRA with the top line first, the layout the CPU backend uses.</summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    /// <exception cref="ArgumentException">The destination is too small for the frame.</exception>
    /// <exception cref="InvalidOperationException">The device is lost.</exception>
    public void ReadPixels(Span<byte> destination)
    {
        ThrowIfDisposed();
        var needed = (long)Size.Width * Size.Height * BytesPerPixel;
        if (destination.Length < needed)
        {
            throw new ArgumentException($"The frame needs {needed} bytes.", nameof(destination));
        }

        if (_device.IsLost)
        {
            throw new InvalidOperationException("The device is lost, so it has no frame to read.");
        }

        _device.ReadPixels(destination[..(int)needed]);
    }

    /// <summary>
    /// Reads the frame just drawn once the GPU has handed it over, as premultiplied BGRA with the top line first. WebGPU gives a
    /// frame back only after a wait, and only from a canvas that keeps its frame, so this is the read that works with every device.
    /// </summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the pixels are in the destination.</returns>
    public async Task ReadPixelsAsync(Memory<byte> destination, CancellationToken cancellationToken)
    {
        ThrowIfDisposed();
        await _device.SettleAsync(cancellationToken).ConfigureAwait(false);
        ReadPixels(destination.Span);
    }

    /// <summary>Makes the texture of every tile in the frame that has none and uploads the pixels of the tiles that changed.</summary>
    private void UploadTiles()
    {
        foreach (ref readonly var batch in _quads.Batches)
        {
            // A tile disposed since it was drawn has no pixels to upload, and its run is skipped when the runs are drawn.
            if (batch.Tile is { } tile && tile.TryLease(out var pixels))
            {
                try
                {
                    Upload(tile, pixels);
                }
                finally
                {
                    tile.EndLease();
                }
            }
        }
    }

    /// <summary>Makes the texture of a tile that has none and copies the pixels into it when they changed.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="pixels">The tile's pixels, held by a lease.</param>
    private void Upload(WebTileSurface tile, ReadOnlySpan<byte> pixels)
    {
        // A texture another backend made belongs to its device, so this one makes its own and fills it.
        var texture = tile.IsUploadedBy(_retired) ? tile.Texture : QuadTextures.White;
        var isNew = texture == QuadTextures.White;
        if (isNew)
        {
            texture = _device.CreateTexture(tile.Width, tile.Height);

            // A tile disposed while its texture was made keeps nothing. The texture is then queued for release, and stays usable
            // until the next frame, so this one still copies into it.
            _ = tile.TryAttach(texture, _retired);
        }

        // Taking the dirty flag clears it, so a tile drawn twice in one frame is uploaded only the first time.
        if (tile.TakeDirty() || isNew)
        {
            _device.UploadTexture(texture, new(tile.Width, tile.Height), tile.Stride, pixels);
        }
    }

    /// <summary>Draws every run in order, changing the clip only when a run needs a different one.</summary>
    private void DrawBatches()
    {
        LayoutRect? boundClip = null;
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Layer == QuadLayer.Begin)
            {
                _device.BeginLayer();
                continue;
            }

            if (batch.IsClear)
            {
                _device.Clear(batch.Color);
                continue;
            }

            if (batch.Layer == QuadLayer.End)
            {
                _device.EndLayer();
            }

            if (PixelClip.Changed(boundClip, batch.Clip))
            {
                SetClip(batch.Clip);
                boundClip = batch.Clip;
            }

            DrawRun(batch);
        }
    }

    /// <summary>Draws one run with the texture it samples: the layer for the quad that closes it, the run's tile, or white for a fill.</summary>
    /// <param name="batch">The run.</param>
    private void DrawRun(in QuadBatch<WebTileSurface> batch)
    {
        if (batch.Layer == QuadLayer.End)
        {
            _device.Draw(QuadTextures.Layer, smooth: false, batch.First, batch.Count);
            return;
        }

        if (batch.Tile is not { } tile)
        {
            _device.Draw(QuadTextures.White, smooth: false, batch.First, batch.Count);
            return;
        }

        // A tile disposed since it was uploaded has no texture any more, and has nothing to show.
        var texture = tile.Texture;
        if (texture != QuadTextures.White)
        {
            _device.Draw(texture, batch.Smooth, batch.First, batch.Count);
        }
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetClip(LayoutRect? clip)
    {
        if (clip is { } area)
        {
            _device.SetClip(PixelClip.Of(area, Size.Width, Size.Height));
            return;
        }

        _device.ClearClip();
    }

    /// <summary>Throws when the backend is disposed. A lost device does not count: it is only reported through <see cref="IsAlive"/>.</summary>
    /// <exception cref="ObjectDisposedException">The backend is disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

    /// <summary>Releases the textures of tiles that were disposed since the last frame.</summary>
    private void ReleaseRetired()
    {
        while (_retired.TryDequeue(out var texture))
        {
            _device.DeleteTexture(texture);
        }
    }
}
