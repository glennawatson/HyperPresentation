// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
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
public sealed unsafe class Direct3DRenderBackend : IRenderBackend
{
    /// <summary>The DXGI format of 8 bit BGRA.</summary>
    private const uint FormatBgra = 87;

    /// <summary>The bind flag of a texture a shader reads.</summary>
    private const uint BindShaderResource = 0x8;

    /// <summary>The GPU objects of tiles that were disposed and wait for the next frame to release them.</summary>
    private readonly ConcurrentQueue<Direct3DRetired> _retired = new();

    /// <summary>The quads of the current frame.</summary>
    private readonly QuadBatcher<Direct3DTileSurface> _quads = new();

    /// <summary>The device.</summary>
    private readonly Direct3DDevice _device;

    /// <summary>The pipeline objects.</summary>
    private readonly Direct3DPipeline _pipeline;

    /// <summary>The pass handed out for every frame, so a frame allocates nothing. It is made on the first frame.</summary>
    private Direct3DFramePass? _pass;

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
    public bool IsAlive => Volatile.Read(ref _disposed) == 0;

    /// <summary>Gets the current frame size in pixels.</summary>
    public SurfaceSize Size { get; private set; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    public QuadBatcher<Direct3DTileSurface> Quads => _quads;

    /// <summary>Checks that Direct3D made a tile's view, releasing the tile's texture when it did not so it does not leak.</summary>
    /// <param name="made">What CreateShaderResourceView returned.</param>
    /// <param name="texture">The tile's texture.</param>
    /// <exception cref="InvalidOperationException">Direct3D could not make the view.</exception>
    public static void KeepTextureIfViewed(int made, nint texture)
    {
        if (made >= 0)
        {
            return;
        }

        Direct3DCalls.Release((void*)texture);
        throw HResult.Failure(made, "make a tile view");
    }

    /// <inheritdoc/>
    public void Resize(in SurfaceSize size)
    {
        ObjectDisposedException.ThrowIf(!IsAlive, this);
        if (size == Size)
        {
            return;
        }

        Size = size.IsEmpty ? default : size;
        _device.Resize(Size.Width, Size.Height);
    }

    /// <inheritdoc/>
    public IFramePass BeginFrame()
    {
        ObjectDisposedException.ThrowIf(!IsAlive, this);
        _quads.Reset();
        return _pass ??= new(this);
    }

    /// <summary>Reads the frame just drawn as premultiplied BGRA with the top line first, the layout the CPU backend uses. Only a backend made without a window can be read.</summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    public void ReadPixels(Span<byte> destination)
    {
        ObjectDisposedException.ThrowIf(!IsAlive, this);
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, (long)Size.Width * Size.Height * sizeof(uint));
        _device.ReadPixels(destination);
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
        if (Size.IsEmpty || !IsAlive || _device.Target is null)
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

    /// <summary>Makes the texture of every tile in the frame that has none and uploads the pixels of the tiles that changed.</summary>
    private void UploadTiles()
    {
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Tile is not { } tile)
            {
                continue;
            }

            if (tile.Texture == 0)
            {
                var texture = _device.CreateTexture(new((uint)tile.Width, (uint)tile.Height, 1, 1, FormatBgra, 1, 0, 0, BindShaderResource, 0, 0));
                void* view;
                KeepTextureIfViewed(Direct3DCalls.CreateShaderResourceView(_device.Device, texture, &view), (nint)texture);
                tile.Texture = (ulong)texture;
                tile.View = (ulong)view;
            }

            // Taking the dirty flag clears it, so a tile drawn twice in one frame is uploaded only the first time.
            if (tile.TakeDirty())
            {
                fixed (byte* pixels = tile.Pixels)
                {
                    Direct3DCalls.UpdateSubresource(_device.Context, (void*)tile.Texture, pixels, (uint)tile.Stride);
                }
            }
        }
    }

    /// <summary>Draws every run in order, changing the texture and sampler only when a run needs a different one.</summary>
    private void DrawBatches()
    {
        var context = _device.Context;
        void* boundView = null;
        void* boundSampler = null;
        var target = _device.Target;
        LayoutRect? boundClip = null;
        foreach (ref readonly var batch in _quads.Batches)
        {
            if (batch.Layer == QuadLayer.Begin)
            {
                // The layer of an earlier fade may still be bound to the shader, which Direct3D would unbind behind our back.
                boundView = _pipeline.WhiteView;
                Direct3DCalls.SetPixelTexture(context, boundView);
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
                target = _device.Target;
                Direct3DCalls.SetRenderTarget(context, target);
            }

            if (PixelClip.Changed(boundClip, batch.Clip))
            {
                SetScissor(batch.Clip);
                boundClip = batch.Clip;
            }

            var view = ViewOf(batch);
            if (view != boundView)
            {
                Direct3DCalls.SetPixelTexture(context, view);
                boundView = view;
            }

            var sampler = batch.Smooth ? _pipeline.Linear : _pipeline.Nearest;
            if (sampler != boundSampler)
            {
                Direct3DCalls.SetPixelSampler(context, sampler);
                boundSampler = sampler;
            }

            Direct3DCalls.Draw(context, (uint)batch.Count, (uint)batch.First);
        }
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetScissor(LayoutRect? clip)
    {
        var width = _device.Width;
        var height = _device.Height;
        var pixels = clip is { } area ? PixelClip.Of(area, width, height) : new PixelClip(0, 0, width, height);
        var scissor = new ScissorRect(pixels.Left, pixels.Top, pixels.Right, pixels.Bottom);
        Direct3DCalls.SetScissor(_device.Context, &scissor);
    }

    /// <summary>Clears the frame or the layer to a colour.</summary>
    /// <param name="target">The render target view being drawn into.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    private void Clear(void* target, uint argb)
    {
        var color = stackalloc float[ClearColor.Channels];
        ClearColor.Fill(argb, new(color, ClearColor.Channels));
        Direct3DCalls.ClearRenderTarget(_device.Context, target, color);
    }

    /// <summary>Starts drawing into the layer, which begins transparent.</summary>
    /// <returns>The render target view of the layer.</returns>
    private void* OpenLayer()
    {
        _device.EnsureLayer();
        var target = _device.LayerTarget;
        Direct3DCalls.SetRenderTarget(_device.Context, target);
        Clear(target, 0);
        return target;
    }

    /// <summary>Gets the view a run samples: the layer for the quad that closes it, the run's tile, or white for a fill.</summary>
    /// <param name="batch">The run.</param>
    /// <returns>The view.</returns>
    private void* ViewOf(in QuadBatch<Direct3DTileSurface> batch)
    {
        if (batch.Layer == QuadLayer.End)
        {
            return _device.LayerView;
        }

        return batch.Tile is { } tile ? (void*)tile.View : _pipeline.WhiteView;
    }

    /// <summary>Releases the GPU objects of tiles that were disposed since the last frame.</summary>
    private void ReleaseRetired()
    {
        while (_retired.TryDequeue(out var retired))
        {
            Direct3DCalls.Release((void*)retired.View);
            Direct3DCalls.Release((void*)retired.Texture);
        }
    }
}
