// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>
/// Draws frames on the GPU with Direct3D 11. A frame's quads are gathered into one vertex array as they are asked for, then uploaded
/// once and drawn in runs that share a texture. Every method must run on one thread.
/// </summary>
[DebuggerDisplay("Direct3DRenderBackend: {Size}")]
public sealed class Direct3DRenderBackend : IRenderBackend, IQuadFrameTarget<Direct3DTileSurface>
{
    /// <summary>The floats of a clear colour: red, green, blue and alpha.</summary>
    private const int ClearChannels = 4;

    /// <summary>The GPU objects of tiles that were disposed and wait for the next frame to release them.</summary>
    private readonly ConcurrentQueue<Direct3DRetired> _retired = new();

    /// <summary>The quads of the current frame.</summary>
    private readonly QuadBatcher<Direct3DTileSurface> _quads = new();

    /// <summary>The device.</summary>
    private readonly Direct3DDevice _device;

    /// <summary>The pipeline objects.</summary>
    private readonly Direct3DPipeline _pipeline;

    /// <summary>The pass handed out for every frame, so a frame allocates nothing. It is made on the first frame.</summary>
    private QuadFramePass<Direct3DTileSurface>? _pass;

    /// <summary>One once the backend is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="Direct3DRenderBackend"/> class that draws into a texture, which tests read back.</summary>
    /// <exception cref="InvalidOperationException">No Direct3D 11 device could be made.</exception>
    public Direct3DRenderBackend()
        : this(0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Direct3DRenderBackend"/> class.</summary>
    /// <param name="window">The window handle frames are shown in, or 0 to draw into a texture.</param>
    /// <exception cref="InvalidOperationException">No Direct3D 11 device could be made.</exception>
    public Direct3DRenderBackend(nint window)
    {
        _device = new(window);
        _pipeline = DisposeOnFailure.Make(_device, Direct3DPipeline.Create);

        Surfaces = new Direct3DSurfaceFactory(_retired);
    }

    /// <inheritdoc/>
    public RenderBackendKind Kind => RenderBackendKind.Direct3D11;

    /// <inheritdoc/>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <inheritdoc/>
    public bool IsAlive => Volatile.Read(ref _disposed) == 0 && !_device.IsLost;

    /// <summary>Gets the current frame size in pixels.</summary>
    public SurfaceSize Size { get; private set; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    public QuadBatcher<Direct3DTileSurface> Quads => _quads;

    /// <summary>Gets the device, which the tests report a lost device to.</summary>
    public Direct3DDevice Device => _device;

    /// <summary>Checks that Direct3D made a tile's view, releasing the tile's texture when it did not so it does not leak.</summary>
    /// <param name="made">What CreateShaderResourceView returned.</param>
    /// <param name="texture">The tile's texture.</param>
    /// <exception cref="InvalidOperationException">Direct3D could not make the view.</exception>
    public static void KeepTextureIfViewed(int made, Direct3DObjectHandle texture)
    {
        if (made >= 0)
        {
            return;
        }

        texture.Dispose();
        throw HResult.Failure(made, "make a tile view");
    }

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

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        ReleaseRetired();
        _pipeline.Dispose();
        _device.Dispose();

        // Disposing a pass presents its frame, which does nothing once the backend is disposed.
        _pass?.Dispose();
    }

    /// <summary>Draws the gathered runs and finishes the frame.</summary>
    public void Present()
    {
        if (Size.IsEmpty || !IsAlive || _device.Target.IsInvalid)
        {
            return;
        }

        ReleaseRetired();
        _quads.EndLayer();
        UploadTiles();
        _pipeline.BeginFrame(_quads.Vertices);
        DrawBatches();
        _device.Present();
    }

    /// <summary>Reads the frame just drawn as premultiplied BGRA with the top line first, the layout the CPU backend uses. Only a backend made without a window can be read.</summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    public void ReadPixels(Span<byte> destination)
    {
        BackendRequests.CheckRead(destination.Length, Size, IsAlive, this);
        _device.ReadPixels(destination);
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
    private void Upload(Direct3DTileSurface tile, ReadOnlySpan<byte> pixels)
    {
        // A texture another backend made belongs to its device, so this one makes its own and fills it.
        var texture = tile.IsUploadedBy(_retired) ? tile.Texture : null;
        var isNew = texture is null;
        if (texture is null)
        {
            var made = _device.CreateTexture(new((uint)tile.Width, (uint)tile.Height, 1, 1, DxgiFormats.Bgra, 1, 0, 0, BindFlags.ShaderResource, 0, 0));
            KeepTextureIfViewed(_device.Device.CreateShaderResourceView(made.ToPointer(), 0, out var view), made);
            texture = made;

            // A tile disposed while its texture was made keeps nothing. The texture is then queued for release, and stays usable until
            // the next frame, so this one still copies into it.
            _ = tile.TryAttach(texture, new(view, ownsHandle: true), _retired);
        }

        // Taking the dirty flag clears it, so a tile drawn twice in one frame is uploaded only the first time.
        if (tile.TakeDirty() || isNew)
        {
            _device.Context.UpdateSubresource(texture.ToPointer(), 0, 0, in MemoryMarshal.GetReference(pixels), (uint)tile.Stride, 0);
        }
    }

    /// <summary>Draws every run in order, changing the texture and sampler only when a run needs a different one.</summary>
    private void DrawBatches()
    {
        var context = _device.Context;
        nint boundView = 0;
        nint boundSampler = 0;
        var target = _device.Target.ToPointer();
        LayoutRect? boundClip = null;
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Layer == QuadLayer.Begin)
            {
                // The layer of an earlier fade may still be bound to the shader, which Direct3D would unbind behind our back.
                boundView = _pipeline.WhiteView.ToPointer();
                context.PSSetShaderResources(0, 1, in boundView);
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
                target = _device.Target.ToPointer();
                context.OMSetRenderTargets(1, in target, 0);
            }

            if (PixelClip.Changed(boundClip, batch.Clip))
            {
                SetScissor(batch.Clip);
                boundClip = batch.Clip;
            }

            DrawRun(batch, ref boundView, ref boundSampler);
        }
    }

    /// <summary>Draws one run, binding its texture and sampler first when they differ from the ones bound.</summary>
    /// <param name="batch">The run.</param>
    /// <param name="boundView">The view bound now, which the run's view replaces.</param>
    /// <param name="boundSampler">The sampler bound now, which the run's sampler replaces.</param>
    private void DrawRun(in QuadBatch<Direct3DTileSurface> batch, ref nint boundView, ref nint boundSampler)
    {
        var view = ViewOf(batch);

        // A tile disposed since it was uploaded has no view any more, and has nothing to show.
        if (view == 0)
        {
            return;
        }

        var context = _device.Context;
        if (view != boundView)
        {
            context.PSSetShaderResources(0, 1, in view);
            boundView = view;
        }

        var sampler = (batch.Smooth ? _pipeline.Linear : _pipeline.Nearest).ToPointer();
        if (sampler != boundSampler)
        {
            context.PSSetSamplers(0, 1, in sampler);
            boundSampler = sampler;
        }

        context.Draw((uint)batch.Count, (uint)batch.First);
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetScissor(LayoutRect? clip)
    {
        var width = _device.Width;
        var height = _device.Height;
        var pixels = clip is { } area ? PixelClip.Of(area, width, height) : new PixelClip(0, 0, width, height);
        var scissor = new ScissorRect(pixels.Left, pixels.Top, pixels.Right, pixels.Bottom);
        _device.Context.RSSetScissorRects(1, in scissor);
    }

    /// <summary>Clears the frame or the layer to a colour.</summary>
    /// <param name="target">The ID3D11RenderTargetView being drawn into.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    private void Clear(nint target, uint argb)
    {
        Span<float> color = stackalloc float[ClearChannels];
        ClearColor.Fill(argb, color);
        _device.Context.ClearRenderTargetView(target, in MemoryMarshal.GetReference(color));
    }

    /// <summary>Starts drawing into the layer, which begins transparent.</summary>
    /// <returns>The ID3D11RenderTargetView of the layer.</returns>
    private nint OpenLayer()
    {
        _device.EnsureLayer();
        var target = _device.LayerTarget.ToPointer();
        _device.Context.OMSetRenderTargets(1, in target, 0);
        Clear(target, 0);
        return target;
    }

    /// <summary>Gets the view a run samples: the layer for the quad that closes it, the run's tile, or white for a fill.</summary>
    /// <param name="batch">The run.</param>
    /// <returns>The ID3D11ShaderResourceView.</returns>
    private nint ViewOf(in QuadBatch<Direct3DTileSurface> batch)
    {
        if (batch.Layer == QuadLayer.End)
        {
            return _device.LayerView.ToPointer();
        }

        // A tile that has no view any more, because it was disposed, gives 0 and its run is skipped.
        return batch.Tile is { } tile ? tile.View?.ToPointer() ?? 0 : _pipeline.WhiteView.ToPointer();
    }

    /// <summary>Throws when the backend is disposed. A lost device does not count: it is only reported through <see cref="IsAlive"/>.</summary>
    /// <exception cref="ObjectDisposedException">The backend is disposed.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

    /// <summary>Releases the GPU objects of tiles that were disposed since the last frame.</summary>
    private void ReleaseRetired()
    {
        while (_retired.TryDequeue(out var retired))
        {
            retired.View.Dispose();
            retired.Texture.Dispose();
        }
    }
}
