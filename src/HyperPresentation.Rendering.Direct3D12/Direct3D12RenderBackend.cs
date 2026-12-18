// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>
/// Draws frames on the GPU with Direct3D 12. A frame's quads are gathered into one vertex array as they are asked for, then uploaded
/// once and drawn in runs that share a texture. Every frame ends by waiting for the GPU, so one frame's objects are free for the next.
/// Every method must run on one thread.
/// </summary>
[DebuggerDisplay("Direct3D12RenderBackend: {Size}")]
public sealed class Direct3D12RenderBackend : IRenderBackend, IQuadFrameTarget<Direct3D12TileSurface>
{
    /// <summary>The slot of the white texture in the view heap.</summary>
    private const int WhiteSlot = 0;

    /// <summary>The floats of a clear colour: red, green, blue and alpha.</summary>
    private const int ClearChannels = 4;

    /// <summary>The GPU textures of tiles that were disposed and wait for the next frame to release them.</summary>
    private readonly ConcurrentQueue<Direct3D12Retired> _retired = new();

    /// <summary>The quads of the current frame.</summary>
    private readonly QuadBatcher<Direct3D12TileSurface> _quads = new();

    /// <summary>The device.</summary>
    private readonly Direct3D12Device _device;

    /// <summary>The pipeline objects.</summary>
    private readonly Direct3D12Pipeline _pipeline;

    /// <summary>The buffer the pixels of changed tiles are copied through.</summary>
    private readonly Direct3D12UploadBuffer _uploads;

    /// <summary>The pass handed out for every frame, so a frame allocates nothing. It is made on the first frame.</summary>
    private QuadFramePass<Direct3D12TileSurface>? _pass;

    /// <summary>One once the backend is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="Direct3D12RenderBackend"/> class that draws into a texture, which tests read back.</summary>
    /// <exception cref="InvalidOperationException">No Direct3D 12 device could be made.</exception>
    public Direct3D12RenderBackend()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Direct3D12RenderBackend"/> class.</summary>
    /// <param name="window">The window handle frames are shown in, or 0 to draw into a texture.</param>
    /// <exception cref="InvalidOperationException">No Direct3D 12 device could be made.</exception>
    public Direct3D12RenderBackend(nint window)
    {
        _device = new(window);
        _pipeline = DisposeOnFailure.Make(_device, Direct3D12Pipeline.Create);

        _uploads = new(_device);
        Surfaces = new Direct3D12SurfaceFactory(_retired);
    }

    /// <inheritdoc/>
    public RenderBackendKind Kind => RenderBackendKind.Direct3D12;

    /// <inheritdoc/>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <inheritdoc/>
    public bool IsAlive => Volatile.Read(ref _disposed) == 0 && !_device.IsLost;

    /// <summary>Gets the current frame size in pixels.</summary>
    public SurfaceSize Size { get; private set; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    public QuadBatcher<Direct3D12TileSurface> Quads => _quads;

    /// <summary>Gets the device, which the tests report a lost device to.</summary>
    public Direct3D12Device Device => _device;

    /// <inheritdoc/>
    public void Resize(in SurfaceSize size)
    {
        ThrowIfDisposed();
        if (!BackendRequests.Resizes(size, Size, out var taken))
        {
            return;
        }

        Size = taken;

        // Every call on a lost device fails, and the window keeps resizing while the owner makes a new backend.
        if (!_device.IsLost)
        {
            _device.Resize(Size.Width, Size.Height);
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

    /// <summary>Reads the frame just drawn as premultiplied BGRA with the top line first, the layout the CPU backend uses. Only a backend made without a window can be read.</summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    public void ReadPixels(Span<byte> destination)
    {
        BackendRequests.CheckRead(destination.Length, Size, IsAlive, this);
        _device.ReadPixels(destination);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        // Frames wait for the GPU when they end, so nothing below is in use any more.
        ReleaseRetired();
        _uploads.Dispose();
        _pipeline.Dispose();
        _device.Dispose();

        // Disposing a pass presents its frame, which does nothing once the backend is disposed.
        _pass?.Dispose();
    }

    /// <summary>Draws the gathered runs and finishes the frame.</summary>
    public void Present()
    {
        if (Size.IsEmpty || !IsAlive || !_device.HasTarget)
        {
            return;
        }

        ReleaseRetired();
        _quads.EndLayer();
        Reserve();
        _device.BeginFrame();
        UploadTiles();
        _pipeline.BeginFrame(_quads.Vertices);
        DrawBatches();
        _device.EndFrame();
    }

    /// <summary>Makes the vertex buffer, the view heap and the upload buffer big enough for the frame, before any command refers to them.</summary>
    private void Reserve()
    {
        var views = 1;
        var bytes = _pipeline.WhitePending ? Direct3D12Textures.UploadSize(1, 1) : 0;
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Layer == QuadLayer.End)
            {
                // The quad that shows the layer reads it through a view of its own.
                views++;
                _device.EnsureLayer();
            }

            // A disposed tile has nothing to upload and its run is skipped when the runs are drawn.
            if (batch.Tile is not { IsDisposed: false } tile)
            {
                continue;
            }

            views++;
            if (tile.UploadPending)
            {
                // The tile is drawn more than once this frame and already has room.
                continue;
            }

            // Taking the flag here, not at the copy, means pixels written after this point wait for the next frame, so the copy never
            // needs more room than was sized.
            var dirty = tile.TakeDirty();

            // A texture another backend made cannot be copied into, so this one needs room to fill its own.
            if (tile.IsUploadedBy(_retired) && !dirty)
            {
                continue;
            }

            tile.UploadPending = true;
            bytes += Direct3D12Textures.UploadSize(tile.Width, tile.Height);
        }

        _pipeline.Reserve(_quads.Vertices.Length, views);
        _uploads.Ensure(bytes);
    }

    /// <summary>Makes the texture of every tile in the frame that has none and records the copy of the pixels of the tiles that changed.</summary>
    private void UploadTiles()
    {
        var cursor = 0;
        if (_pipeline.WhitePending)
        {
            var white = uint.MaxValue;
            Direct3D12Textures.Copy(_device, _uploads, cursor, new(_pipeline.White, 1, 1, sizeof(uint), IsNew: true), MemoryMarshal.AsBytes(new ReadOnlySpan<uint>(in white)));
            cursor += Direct3D12Textures.UploadSize(1, 1);
            _pipeline.WhiteWritten();
        }

        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Tile is { } tile)
            {
                cursor = UploadTile(tile, cursor);
            }
        }
    }

    /// <summary>Uploads one tile if it is new or changed.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="cursor">The next free offset in the upload buffer.</param>
    /// <returns>The next free offset after the tile.</returns>
    private int UploadTile(Direct3D12TileSurface tile, int cursor)
    {
        // A tile disposed since the room was sized is not uploaded, and its room stays unused.
        if (!tile.TryLease(out var pixels))
        {
            tile.UploadPending = false;
            return cursor;
        }

        try
        {
            return Upload(tile, pixels, cursor);
        }
        finally
        {
            tile.EndLease();
        }
    }

    /// <summary>Makes the texture of a tile that has none and records the copy of the pixels into it when the tile changed.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="pixels">The tile's pixels, held by a lease.</param>
    /// <param name="cursor">The next free offset in the upload buffer.</param>
    /// <returns>The next free offset after the tile.</returns>
    private int Upload(Direct3D12TileSurface tile, ReadOnlySpan<byte> pixels, int cursor)
    {
        // A texture another backend made belongs to its device, so this one makes its own and fills it.
        var texture = tile.IsUploadedBy(_retired) ? tile.Texture : null;
        var isNew = texture is null;
        if (texture is null)
        {
            var made = _device.CreateTexture(tile.Width, tile.Height, 0, Direct3D12Device.StateCopyDestination);

            // A tile disposed while its texture was made keeps nothing. The texture is then queued for release, and stays usable until
            // the next frame, so this one still copies into it.
            _ = tile.TryAttach(made, _retired);
            texture = made;
        }

        // Clearing the flag means a tile drawn twice in one frame is uploaded only the first time.
        if (!tile.UploadPending)
        {
            return cursor;
        }

        tile.UploadPending = false;
        var size = Direct3D12Textures.UploadSize(tile.Width, tile.Height);
        Direct3D12Textures.Copy(_device, _uploads, cursor, new(texture, tile.Width, tile.Height, tile.Stride, isNew), pixels);
        return cursor + size;
    }

    /// <summary>Draws every run in order, changing the texture and sampler only when a run needs a different one.</summary>
    private void DrawBatches()
    {
        var list = _device.List;
        var nextSlot = WhiteSlot + 1;
        var boundSlot = -1;
        var boundSmooth = -1;
        var target = _device.Target;
        LayoutRect? boundClip = null;
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Layer == QuadLayer.Begin)
            {
                target = OpenLayer();
                continue;
            }

            if (batch.IsClear)
            {
                Clear(target, batch.Color);
                continue;
            }

            if (batch.Layer == QuadLayer.End)
            {
                _device.CloseLayer();
                target = _device.Target;
                list.OMSetRenderTargets(1, in target, 1, 0);
            }

            // The scissor of the whole frame is set as the frame starts, so a run is only limited when its clip differs from the last.
            if (PixelClip.Changed(boundClip, batch.Clip))
            {
                SetScissor(batch.Clip);
                boundClip = batch.Clip;
            }

            DrawRun(batch, ref nextSlot, ref boundSlot, ref boundSmooth);
        }
    }

    /// <summary>Draws one run, binding its texture view and sampler first when they differ from the ones bound.</summary>
    /// <param name="batch">The run.</param>
    /// <param name="nextSlot">The next free slot of the view heap.</param>
    /// <param name="boundSlot">The slot bound now, which the run's slot replaces.</param>
    /// <param name="boundSmooth">The sampler bound now, 1 for the smooth one and 0 for the nearest, which the run's sampler replaces.</param>
    private void DrawRun(in QuadBatch<Direct3D12TileSurface> batch, ref int nextSlot, ref int boundSlot, ref int boundSmooth)
    {
        if (!TryWriteRunView(batch, ref nextSlot, out var slot))
        {
            return;
        }

        if (slot != boundSlot)
        {
            _pipeline.BindView(slot);
            boundSlot = slot;
        }

        var smooth = batch.Smooth ? 1 : 0;
        if (smooth != boundSmooth)
        {
            _pipeline.BindSampler(batch.Smooth);
            boundSmooth = smooth;
        }

        _device.List.DrawInstanced((uint)batch.Count, 1, (uint)batch.First, 0);
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetScissor(LayoutRect? clip)
    {
        var pixels = clip is { } area ? PixelClip.Of(area, _device.Width, _device.Height) : new PixelClip(0, 0, _device.Width, _device.Height);
        var scissor = new ScissorRect(pixels.Left, pixels.Top, pixels.Right, pixels.Bottom);
        _device.List.RSSetScissorRects(1, in scissor);
    }

    /// <summary>Clears the frame or the layer to a colour.</summary>
    /// <param name="target">The render target being drawn into.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    private void Clear(nuint target, uint argb)
    {
        Span<float> color = stackalloc float[ClearChannels];
        ClearColor.Fill(argb, color);
        _device.List.ClearRenderTargetView(target, in MemoryMarshal.GetReference(color), 0, 0);
    }

    /// <summary>Starts drawing into the layer, which begins transparent.</summary>
    /// <returns>The render target of the layer.</returns>
    private nuint OpenLayer()
    {
        var target = _device.LayerTarget;
        _device.OpenLayer();
        _device.List.OMSetRenderTargets(1, in target, 1, 0);
        Clear(target, 0);
        return target;
    }

    /// <summary>
    /// Writes the view a run samples into the next free slot of the view heap: the layer for the quad that closes it, or the run's
    /// tile. A fill samples the white texture, whose view is there already.
    /// </summary>
    /// <param name="batch">The run.</param>
    /// <param name="nextSlot">The next free slot.</param>
    /// <param name="slot">Receives the slot the run binds.</param>
    /// <returns><see langword="true"/> when the run has something to draw; <see langword="false"/> for the run of a tile that was disposed.</returns>
    private bool TryWriteRunView(in QuadBatch<Direct3D12TileSurface> batch, ref int nextSlot, out int slot)
    {
        // The views were sized for the tiles that were not disposed then, and a tile stays disposed, so a disposed tile never takes a slot.
        if (batch.Tile is { IsDisposed: true })
        {
            slot = WhiteSlot;
            return false;
        }

        var texture = batch.Layer == QuadLayer.End ? _device.Layer : batch.Tile?.Texture;
        if (texture is null || texture.IsInvalid)
        {
            // A fill has no texture of its own and samples the white one.
            slot = WhiteSlot;
            return true;
        }

        slot = nextSlot;
        nextSlot++;
        _pipeline.WriteView(slot, texture);
        return true;
    }

    /// <summary>Throws when the backend is disposed. A lost device does not count: it is only reported through <see cref="IsAlive"/>.</summary>
    /// <exception cref="ObjectDisposedException">The backend is disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

    /// <summary>Releases the GPU textures of tiles that were disposed since the last frame.</summary>
    private void ReleaseRetired()
    {
        while (_retired.TryDequeue(out var retired))
        {
            retired.Texture.Dispose();
        }
    }
}
