// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using CoreAnimation;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;
using Metal;

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// The Metal objects of the backend and the drawing of a frame: the GPU, its command queue, the pipeline with premultiplied
/// blending, the two samplers, a white texture for solid fills, the vertex buffer and where frames go, which is a CAMetalLayer or
/// a texture that tests read back.
/// </summary>
/// <remarks>
/// Everything made once, or once a tile, goes through the macOS bindings. Drawing a frame does not: each frame Metal hands out a new
/// drawable, command buffer and encoder, and the bindings make a managed object for each, so the frame is encoded through the
/// handles of the objects made here, and draws without allocating.
/// </remarks>
[DebuggerDisplay("MetalDevice: {Width} x {Height}")]
public sealed unsafe class MetalDevice : IDisposable
{
    /// <summary>The size of the frame constants: the two scale floats and two unused floats.</summary>
    private const int FrameConstantsFloats = 4;

    /// <summary>The buffer index of the frame constants in the vertex function.</summary>
    private const nuint FrameConstantsIndex = 1;

    /// <summary>The width and height of clip space, which runs from -1 to 1.</summary>
    private const float ClipSpan = 2F;

    /// <summary>The largest channel value.</summary>
    private const double ChannelMax = 255;

    /// <summary>The mask of one channel.</summary>
    private const uint ChannelMask = 0xFF;

    /// <summary>The bit shift of the red channel in 0xAARRGGBB.</summary>
    private const int RedShift = 16;

    /// <summary>The bit shift of the green channel in 0xAARRGGBB.</summary>
    private const int GreenShift = 8;

    /// <summary>The bit shift of the alpha channel in 0xAARRGGBB.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The vertices the first vertex buffer holds, enough for a few hundred quads.</summary>
    private const int FirstVertexCapacity = 4096;

    /// <summary>The CAMetalLayer frames are shown in, or <see langword="null"/> when they go to a texture.</summary>
    private readonly CAMetalLayer? _layer;

    /// <summary>The GPU.</summary>
    private readonly IMTLDevice _device;

    /// <summary>The render pass every frame uses, with only its target and load action changed each frame.</summary>
    private readonly MTLRenderPassDescriptor _pass = new();

    /// <summary>The colour attachment of <see cref="_pass"/>.</summary>
    private readonly MTLRenderPassColorAttachmentDescriptor _attachment;

    /// <summary>The command queue.</summary>
    private IMTLCommandQueue? _queue;

    /// <summary>The pipeline with premultiplied alpha blending.</summary>
    private IMTLRenderPipelineState? _pipeline;

    /// <summary>The sampler that picks the nearest texel.</summary>
    private IMTLSamplerState? _nearest;

    /// <summary>The sampler that blends the four nearest texels.</summary>
    private IMTLSamplerState? _linear;

    /// <summary>The white texture solid fills sample.</summary>
    private IMTLTexture? _white;

    /// <summary>The vertex buffer.</summary>
    private IMTLBuffer? _vertices;

    /// <summary>The texture frames go to when there is no layer.</summary>
    private IMTLTexture? _frameTexture;

    /// <summary>The texture a fading layer is drawn into, made the first time a frame of this size fades.</summary>
    private IMTLTexture? _fadeTexture;

    /// <summary>The number of vertices the vertex buffer holds.</summary>
    private int _vertexCapacity;

    /// <summary>The render command encoder of the pass being encoded.</summary>
    private nint _encoder;

    /// <summary>The handle of the texture bound in the pass, or 0.</summary>
    private nint _boundTexture;

    /// <summary>The handle of the sampler bound in the pass, or 0.</summary>
    private nint _boundSampler;

    /// <summary>The clip the scissor of the pass is set to, or <see langword="null"/> for the whole target.</summary>
    private LayoutRect? _boundClip;

    /// <summary>Initializes a new instance of the <see cref="MetalDevice"/> class, with none of its objects made yet.</summary>
    /// <param name="layer">The CAMetalLayer, or <see langword="null"/> to draw into a texture.</param>
    /// <param name="device">The GPU.</param>
    private MetalDevice(CAMetalLayer? layer, IMTLDevice device)
    {
        _layer = layer;
        _device = device;
        _attachment = _pass.ColorAttachments[0];
        _attachment.StoreAction = MTLStoreAction.Store;
    }

    /// <summary>Gets the frame width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets the frame height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Makes a device on the machine's GPU.</summary>
    /// <param name="layer">The CAMetalLayer, or <see langword="null"/> to draw into a texture.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use, or Metal rejected the shaders.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MetalDevice Create(CAMetalLayer? layer) => Create(layer, MTLDevice.SystemDefault);

    /// <summary>Makes a device on a given GPU, releasing what was made when Metal rejects one of its objects.</summary>
    /// <param name="layer">The CAMetalLayer, or <see langword="null"/> to draw into a texture.</param>
    /// <param name="device">The GPU, or <see langword="null"/> when the machine has none.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">There is no GPU, or Metal rejected the shaders.</exception>
    public static MetalDevice Create(CAMetalLayer? layer, IMTLDevice? device)
    {
        if (device is null)
        {
            throw new InvalidOperationException("The machine has no GPU Metal can use.");
        }

        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            return DisposeOnFailure.Run(new MetalDevice(layer, device), static made => made.Build());
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Releases the textures of tiles that were disposed since the last frame.</summary>
    /// <param name="retired">The textures.</param>
    public static void ReleaseRetired(ConcurrentQueue<IMTLTexture> retired)
    {
        while (retired.TryDequeue(out var texture))
        {
            texture.Dispose();
        }
    }

    /// <summary>Compiles the shaders and makes the pipeline with premultiplied alpha blending.</summary>
    /// <param name="device">The GPU.</param>
    /// <param name="shaders">The shader source, with a vertexMain and a fragmentMain function.</param>
    /// <returns>The pipeline state.</returns>
    /// <exception cref="InvalidOperationException">Metal rejected the shaders or the pipeline.</exception>
    public static IMTLRenderPipelineState CreatePipeline(IMTLDevice device, string shaders)
    {
        using var options = new MTLCompileOptions();
        using var library = device.CreateLibrary(shaders, options, out _) ?? throw new InvalidOperationException("Metal rejected the compositor shaders.");
        using var vertex = library.CreateFunction(MetalShaderSource.VertexFunction);
        using var fragment = library.CreateFunction(MetalShaderSource.FragmentFunction);
        using var descriptor = new MTLRenderPipelineDescriptor { VertexFunction = vertex, FragmentFunction = fragment };
        using var attachment = descriptor.ColorAttachments[0];
        attachment.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        attachment.BlendingEnabled = true;
        attachment.SourceRgbBlendFactor = MTLBlendFactor.One;
        attachment.SourceAlphaBlendFactor = MTLBlendFactor.One;
        attachment.DestinationRgbBlendFactor = MTLBlendFactor.OneMinusSourceAlpha;
        attachment.DestinationAlphaBlendFactor = MTLBlendFactor.OneMinusSourceAlpha;
        return Made(device.CreateRenderPipelineState(descriptor, out _));
    }

    /// <summary>Checks that Metal made the pipeline.</summary>
    /// <param name="pipeline">The pipeline state, or <see langword="null"/> when Metal rejected it.</param>
    /// <returns>The pipeline state.</returns>
    /// <exception cref="InvalidOperationException">Metal rejected the pipeline.</exception>
    public static IMTLRenderPipelineState Made(IMTLRenderPipelineState? pipeline) =>
        pipeline ?? throw new InvalidOperationException("Metal rejected the compositor pipeline.");

    /// <summary>Checks that Metal made a texture to draw a fading layer into.</summary>
    /// <param name="texture">The texture, or <see langword="null"/> when Metal made none.</param>
    /// <returns>The texture.</returns>
    /// <exception cref="InvalidOperationException">Metal made no texture.</exception>
    public static IMTLTexture MadeLayer(IMTLTexture? texture) =>
        texture ?? throw new InvalidOperationException("Metal made no texture to draw a fading layer into.");

    /// <summary>Gets the clear colour of a run, as Metal takes it, from a colour in 0xAARRGGBB.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns>The premultiplied colour with each channel from 0 to 1.</returns>
    public static MTLClearColor ClearColorOf(uint argb)
    {
        var color = PremultipliedColor.FromArgb(argb);
        return new(
            ((color >> RedShift) & ChannelMask) / ChannelMax,
            ((color >> GreenShift) & ChannelMask) / ChannelMax,
            (color & ChannelMask) / ChannelMax,
            (color >> AlphaShift) / ChannelMax);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _fadeTexture?.Dispose();
        _frameTexture?.Dispose();
        _vertices?.Dispose();
        _white?.Dispose();
        _linear?.Dispose();
        _nearest?.Dispose();
        _pipeline?.Dispose();
        _queue?.Dispose();
        _attachment.Dispose();
        _pass.Dispose();
        _device.Dispose();
    }

    /// <summary>Makes the frame target again for a new size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="InvalidOperationException">Metal made no texture to draw the frame into.</exception>
    public void Resize(int width, int height)
    {
        Width = width;
        Height = height;
        _frameTexture?.Dispose();
        _frameTexture = null;
        _fadeTexture?.Dispose();
        _fadeTexture = null;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        if (_layer is not null)
        {
            _layer.DrawableSize = new(width, height);
            return;
        }

        var pool = NativeMethods.AutoreleasePoolPush();
        _frameTexture = CreateTexture(_device, width, height, renderTarget: true)
            ?? throw new InvalidOperationException($"Metal made no {width} by {height} frame texture.");
        NativeMethods.AutoreleasePoolPop(pool);
    }

    /// <summary>Uploads what changed, draws the runs of a frame and presents it.</summary>
    /// <param name="quads">The quads of the frame.</param>
    public void DrawFrame(QuadBatcher<MetalTileSurface> quads)
    {
        // The drawable and the command buffer are autoreleased, so each frame has its own pool.
        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            var drawable = _layer is not null ? NativeMethods.Send(_layer.Handle, Selectors.NextDrawable) : 0;
            var target = drawable != 0 ? NativeMethods.Send(drawable, Selectors.Texture) : HandleOf(_frameTexture);
            if (target == 0)
            {
                return;
            }

            UploadTiles(quads.Batches);
            UploadVertices(quads.Vertices);
            ArgumentNullException.ThrowIfNull(_queue);
            var commands = NativeMethods.Send(_queue.Handle, Selectors.CommandBuffer);
            Encode(commands, target, quads.Batches);
            if (drawable != 0)
            {
                NativeMethods.SendVoid(commands, Selectors.PresentDrawable, drawable);
            }

            NativeMethods.SendVoid(commands, Selectors.Commit);
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Reads the frame texture as BGRA with the top line first. Only frames drawn without a layer can be read.</summary>
    /// <param name="destination">Receives width * height * 4 bytes.</param>
    /// <exception cref="InvalidOperationException">The frame goes to a layer.</exception>
    public void ReadPixels(Span<byte> destination)
    {
        if (_frameTexture is null)
        {
            throw new InvalidOperationException("Only a frame drawn without a layer can be read back.");
        }

        var pool = NativeMethods.AutoreleasePoolPush();
        try
        {
            // Waiting on an empty command buffer waits for the frame before it, because the queue runs its buffers in order.
            ArgumentNullException.ThrowIfNull(_queue);
            using var commands = _queue.CommandBuffer();
            ArgumentNullException.ThrowIfNull(commands);
            if (_frameTexture.StorageMode == MTLStorageMode.Managed)
            {
                using var blit = commands.BlitCommandEncoder;
                ArgumentNullException.ThrowIfNull(blit);
                blit.Synchronize(_frameTexture);
                blit.EndEncoding();
            }

            commands.Commit();
            commands.WaitUntilCompleted();
            fixed (byte* pixels = destination)
            {
                _frameTexture.GetBytes((nint)pixels, (nuint)(Width * BytesPerPixel), Region(Width, Height), 0);
            }
        }
        finally
        {
            NativeMethods.AutoreleasePoolPop(pool);
        }
    }

    /// <summary>Gets the region of a whole texture.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The region.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static MTLRegion Region(int width, int height) => new(new MTLOrigin(0, 0, 0), new MTLSize(width, height, 1));

    /// <summary>Gets the handle of an object for a call that takes one, or 0 for none.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The handle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint HandleOf(ObjCRuntime.INativeObject? value) => value is null ? 0 : value.Handle;

    /// <summary>Makes a sampler that clamps at the edges, which is Metal's default.</summary>
    /// <param name="device">The GPU.</param>
    /// <param name="filter">How texels are picked.</param>
    /// <returns>The sampler state.</returns>
    private static IMTLSamplerState? CreateSampler(IMTLDevice device, MTLSamplerMinMagFilter filter)
    {
        using var descriptor = new MTLSamplerDescriptor { MinFilter = filter, MagFilter = filter };
        return device.CreateSamplerState(descriptor);
    }

    /// <summary>Makes a BGRA texture.</summary>
    /// <param name="device">The GPU.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="renderTarget">Whether frames are drawn into the texture.</param>
    /// <returns>The texture.</returns>
    private static IMTLTexture? CreateTexture(IMTLDevice device, int width, int height, bool renderTarget)
    {
        using var descriptor = MTLTextureDescriptor.CreateTexture2DDescriptor(MTLPixelFormat.BGRA8Unorm, (nuint)width, (nuint)height, false);
        if (renderTarget)
        {
            descriptor.Usage = MTLTextureUsage.RenderTarget | MTLTextureUsage.ShaderRead;
        }

        return device.CreateTexture(descriptor);
    }

    /// <summary>
    /// Starts a render pass on a target and binds what every run shares. A pass starts with no texture or sampler bound and the scissor
    /// over the whole target.
    /// </summary>
    /// <param name="commands">The command buffer.</param>
    /// <param name="target">The handle of the texture drawn into.</param>
    /// <param name="clear">The colour the pass starts from, as 0xAARRGGBB, or <see langword="null"/> to keep what the target holds.</param>
    private void StartPass(nint commands, nint target, uint? clear)
    {
        // The target is a raw handle the frame was handed: setting it through the bindings would make a managed object for it.
        NativeMethods.SendVoid(_attachment.Handle, Selectors.SetTexture, target);
        _attachment.LoadAction = clear is null ? MTLLoadAction.Load : MTLLoadAction.Clear;
        if (clear is { } argb)
        {
            _attachment.ClearColor = ClearColorOf(argb);
        }

        var encoder = NativeMethods.Send(commands, Selectors.RenderCommandEncoder, _pass.Handle);
        var scale = stackalloc float[FrameConstantsFloats];
        scale[0] = ClipSpan / Width;
        scale[1] = ClipSpan / Height;
        NativeMethods.SendVoid(encoder, Selectors.SetRenderPipelineState, HandleOf(_pipeline));
        NativeMethods.SendVertexBuffer(encoder, Selectors.SetVertexBuffer, HandleOf(_vertices), 0, 0);
        NativeMethods.SendVertexBytes(encoder, Selectors.SetVertexBytes, scale, FrameConstantsFloats * sizeof(float), FrameConstantsIndex);
        _encoder = encoder;
        _boundTexture = 0;
        _boundSampler = 0;
        _boundClip = null;
    }

    /// <summary>Ends the pass being encoded and starts the next one, on another target or from a clear.</summary>
    /// <param name="commands">The command buffer.</param>
    /// <param name="target">The handle of the texture drawn into next.</param>
    /// <param name="clear">The colour the next pass starts from, or <see langword="null"/> to keep what the target holds.</param>
    private void NextPass(nint commands, nint target, uint? clear)
    {
        NativeMethods.SendVoid(_encoder, Selectors.EndEncoding);
        StartPass(commands, target, clear);
    }

    /// <summary>
    /// Encodes every run in order. A pass can only clear as it starts, so a clear ends the pass and starts another, and a fading layer
    /// is drawn in a pass of its own before the frame is taken up again.
    /// </summary>
    /// <param name="commands">The command buffer.</param>
    /// <param name="target">The handle of the frame's texture.</param>
    /// <param name="batches">The runs of the frame.</param>
    private void Encode(nint commands, nint target, ReadOnlySpan<QuadBatch<MetalTileSurface>> batches)
    {
        // A frame that starts with a clear draws it as its first pass starts.
        var clears = !batches.IsEmpty && batches[0].IsClear;
        StartPass(commands, target, clears ? batches[0].Color : null);
        var current = target;
        for (var i = clears ? 1 : 0; i < batches.Length; i++)
        {
            ref readonly var batch = ref batches[i];
            if (batch.Layer == QuadLayer.Begin)
            {
                _fadeTexture ??= MadeLayer(CreateTexture(_device, Width, Height, renderTarget: true));
                current = HandleOf(_fadeTexture);
                NextPass(commands, current, 0U);
                continue;
            }

            if (batch.IsClear)
            {
                NextPass(commands, current, batch.Color);
                continue;
            }

            if (batch.Layer == QuadLayer.End)
            {
                current = target;
                NextPass(commands, current, null);
            }

            DrawRun(batch);
        }

        NativeMethods.SendVoid(_encoder, Selectors.EndEncoding);
    }

    /// <summary>Makes the queue, the pipeline, the samplers, the white texture and the vertex buffer, and points the layer at the GPU.</summary>
    /// <exception cref="InvalidOperationException">Metal rejected the shaders or the pipeline.</exception>
    private void Build()
    {
        _queue = _device.CreateCommandQueue();
        _pipeline = CreatePipeline(_device, MetalShaderSource.Text);
        _nearest = CreateSampler(_device, MTLSamplerMinMagFilter.Nearest);
        _linear = CreateSampler(_device, MTLSamplerMinMagFilter.Linear);
        _white = CreateTexture(_device, 1, 1, renderTarget: false);
        var white = uint.MaxValue;
        _white?.ReplaceRegion(Region(1, 1), 0, (nint)(&white), sizeof(uint));
        _vertexCapacity = FirstVertexCapacity;
        _vertices = _device.CreateBuffer((nuint)(FirstVertexCapacity * sizeof(QuadVertex)), MTLResourceOptions.CpuCacheModeDefault);
        if (_layer is null)
        {
            return;
        }

        _layer.Device = _device;
        _layer.PixelFormat = MTLPixelFormat.BGRA8Unorm;
        _layer.FramebufferOnly = true;
    }

    /// <summary>Makes the texture of every tile in the frame that has none and uploads the pixels of the tiles that changed.</summary>
    /// <param name="batches">The runs of the frame.</param>
    private void UploadTiles(ReadOnlySpan<QuadBatch<MetalTileSurface>> batches)
    {
        foreach (ref readonly var batch in batches)
        {
            if (batch.Tile is not { } tile)
            {
                continue;
            }

            tile.Texture ??= CreateTexture(_device, tile.Width, tile.Height, renderTarget: false);

            // Taking the dirty flag clears it, so a tile drawn twice in one frame is uploaded only the first time.
            if (tile.Texture is { } texture && tile.TakeDirty())
            {
                fixed (byte* pixels = tile.Pixels)
                {
                    texture.ReplaceRegion(Region(tile.Width, tile.Height), 0, (nint)pixels, (nuint)tile.Stride);
                }
            }
        }
    }

    /// <summary>Copies the frame's vertices into the vertex buffer, making a larger buffer when they do not fit.</summary>
    /// <param name="vertices">The vertices.</param>
    private void UploadVertices(ReadOnlySpan<QuadVertex> vertices)
    {
        if (vertices.Length > _vertexCapacity)
        {
            _vertices?.Dispose();
            _vertexCapacity = Math.Max(vertices.Length, _vertexCapacity + _vertexCapacity);
            _vertices = _device.CreateBuffer((nuint)(_vertexCapacity * sizeof(QuadVertex)), MTLResourceOptions.CpuCacheModeDefault);
        }

        if (!vertices.IsEmpty && _vertices is not null)
        {
            vertices.CopyTo(new((void*)_vertices.Contents, vertices.Length));
        }
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="encoder">The render command encoder.</param>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetScissor(nint encoder, LayoutRect? clip)
    {
        var pixels = clip is { } area ? PixelClip.Of(area, Width, Height) : new PixelClip(0, 0, Width, Height);
        NativeMethods.SendScissor(encoder, Selectors.SetScissorRect, new((nuint)pixels.Left, (nuint)pixels.Top, (nuint)pixels.Width, (nuint)pixels.Height));
    }

    /// <summary>Draws one run, changing the scissor, texture and sampler only when it needs different ones.</summary>
    /// <param name="batch">The run.</param>
    private void DrawRun(in QuadBatch<MetalTileSurface> batch)
    {
        if (PixelClip.Changed(_boundClip, batch.Clip))
        {
            SetScissor(_encoder, batch.Clip);
            _boundClip = batch.Clip;
        }

        var texture = TextureOf(batch);
        if (texture != _boundTexture)
        {
            NativeMethods.SendVoidAtIndex(_encoder, Selectors.SetFragmentTexture, texture, 0);
            _boundTexture = texture;
        }

        var sampler = HandleOf(batch.Smooth ? _linear : _nearest);
        if (sampler != _boundSampler)
        {
            NativeMethods.SendVoidAtIndex(_encoder, Selectors.SetFragmentSamplerState, sampler, 0);
            _boundSampler = sampler;
        }

        NativeMethods.SendDraw(_encoder, Selectors.DrawPrimitives, (nuint)MTLPrimitiveType.Triangle, (nuint)batch.First, (nuint)batch.Count);
    }

    /// <summary>Gets the texture a run samples: the layer for the quad that closes it, the run's tile, or white for a fill.</summary>
    /// <param name="batch">The run.</param>
    /// <returns>The handle of the texture.</returns>
    private nint TextureOf(in QuadBatch<MetalTileSurface> batch)
    {
        if (batch.Layer == QuadLayer.End)
        {
            return HandleOf(_fadeTexture);
        }

        return batch.Tile?.Texture is { } texture ? (nint)texture.Handle : HandleOf(_white);
    }
}
