// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Metal.Interop;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// The Metal objects of the backend and the drawing of a frame: the GPU, its command queue, the pipeline with premultiplied
/// blending, the two samplers, a white texture for solid fills, a vertex buffer for each of the frames that may be in flight and where
/// frames go, which is a CAMetalLayer or a texture that tests read back.
/// </summary>
/// <remarks>
/// Every Metal call is a typed Objective-C message on a raw handle, so no call makes a managed object. Objects kept past a call are
/// held through <see cref="ObjectiveCReference"/>; a frame's drawable, command buffer and encoder are autoreleased into the frame's pool
/// and held by nothing managed, so a frame draws without allocating.
/// </remarks>
[DebuggerDisplay("MetalDevice: {Width} x {Height}")]
public sealed class MetalDevice : IDisposable
{
    /// <summary>The size of the frame constants: the two scale floats and two unused floats.</summary>
    private const int FrameConstantsFloats = 4;

    /// <summary>The buffer index of the frame constants in the vertex function.</summary>
    private const nuint FrameConstantsIndex = 1;

    /// <summary>The slot of the texture and the sampler in the fragment function.</summary>
    private const nuint FragmentSlot = 0;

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

    /// <summary>
    /// The options of a vertex buffer: shared memory, which the CPU writes and the GPU reads (the default for a buffer, stated so it
    /// stays so), and the default cache mode, because Apple advises write combining only where normal caching is known to cost
    /// (https://developer.apple.com/documentation/metal/mtlcpucachemode/writecombined).
    /// </summary>
    private const MetalResourceOptions VertexBufferOptions = MetalResourceOptions.StorageModeShared;

    /// <summary>Takes and gives back the holds on the objects made here.</summary>
    private readonly ObjectiveCRuntimeHolds _holds;

    /// <summary>The CAMetalLayer frames are shown in, or <see langword="null"/> when they go to a texture.</summary>
    private readonly ObjectiveCReference? _layer;

    /// <summary>The GPU.</summary>
    private readonly ObjectiveCReference _device;

    /// <summary>The Metal classes.</summary>
    private readonly MetalClasses _classes;

    /// <summary>The render pass every frame uses, with only its target and load action changed each frame.</summary>
    private readonly ObjectiveCReference _pass;

    /// <summary>The colour attachment of <see cref="_pass"/>.</summary>
    private readonly ObjectiveCReference _attachment;

    /// <summary>The command queue.</summary>
    private readonly ObjectiveCReference _queue;

    /// <summary>The frames in flight, which keeps the CPU from writing what the GPU still reads.</summary>
    private readonly FrameRing _ring = new();

    /// <summary>The vertex buffer of each frame slot, made when the slot first needs one. A slot's buffer is written only after the frame that last used it finished.</summary>
    private readonly ObjectiveCReference?[] _vertexBuffers = new ObjectiveCReference?[FrameRing.Slots];

    /// <summary>The number of vertices each slot's vertex buffer holds.</summary>
    private readonly int[] _vertexCapacities = new int[FrameRing.Slots];

    /// <summary>The pipeline with premultiplied alpha blending.</summary>
    private ObjectiveCReference? _pipeline;

    /// <summary>The sampler that picks the nearest texel.</summary>
    private ObjectiveCReference? _nearest;

    /// <summary>The sampler that blends the four nearest texels.</summary>
    private ObjectiveCReference? _linear;

    /// <summary>The white texture solid fills sample.</summary>
    private ObjectiveCReference? _white;

    /// <summary>The texture frames go to when there is no layer.</summary>
    private ObjectiveCReference? _frameTexture;

    /// <summary>The texture a fading layer is drawn into, made the first time a frame of this size fades.</summary>
    private ObjectiveCReference? _fadeTexture;

    /// <summary>The render command encoder of the pass being encoded.</summary>
    private nint _encoder;

    /// <summary>The handle of the texture bound in the pass, or 0.</summary>
    private nint _boundTexture;

    /// <summary>The handle of the sampler bound in the pass, or 0.</summary>
    private nint _boundSampler;

    /// <summary>The clip the scissor of the pass is set to, or <see langword="null"/> for the whole target.</summary>
    private LayoutRect? _boundClip;

    /// <summary>Initializes a new instance of the <see cref="MetalDevice"/> class, with the pass and the queue made and nothing else.</summary>
    /// <param name="holds">Takes and gives back holds.</param>
    /// <param name="layer">The CAMetalLayer, or <see langword="null"/> to draw into a texture.</param>
    /// <param name="device">The GPU.</param>
    /// <param name="classes">The Metal classes.</param>
    /// <param name="queue">The device's command queue.</param>
    /// <exception cref="InvalidOperationException">Metal made no render pass descriptor.</exception>
    private MetalDevice(ObjectiveCRuntimeHolds holds, ObjectiveCReference? layer, ObjectiveCReference device, MetalClasses classes, ObjectiveCReference queue)
    {
        _holds = holds;
        _layer = layer;
        _device = device;
        _classes = classes;
        _queue = queue;
        _pass = MetalRequired.Made(MetalObjects.New(holds, classes.RenderPassDescriptor), "render pass descriptor");
        _attachment = MetalRequired.Made(ObjectiveCReference.Keep(holds, MetalObjects.FirstColorAttachment(_pass.Object).ToPointer()), "colour attachment");
        ObjectiveCMessages.SendVoid(_attachment.Object, Selectors.SetStoreAction, (nuint)MetalStoreAction.Store);
    }

    /// <summary>Gets the textures of disposed tiles this device made, which wait for the next frame to release them.</summary>
    public ConcurrentQueue<ObjectiveCReference> Retired { get; } = new();

    /// <summary>Gets the frame width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets the frame height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Makes a device on the machine's GPU.</summary>
    /// <param name="layer">The CAMetalLayer, which the device holds while it lives, or none to draw into a texture.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use, or Metal rejected the shaders.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static MetalDevice Create(ObjectiveCObject layer) => Create(layer, MetalObjects.CreateSystemDefaultDevice(new ObjectiveCRuntimeHolds()));

    /// <summary>Makes a device on a given GPU, releasing what was made when Metal rejects one of its objects.</summary>
    /// <param name="layer">The CAMetalLayer, which the device holds while it lives, or none to draw into a texture.</param>
    /// <param name="device">The GPU, which the device owns from here on, or <see langword="null"/> when the machine has none.</param>
    /// <returns>The device.</returns>
    /// <exception cref="InvalidOperationException">There is no GPU, or Metal rejected the shaders.</exception>
    public static MetalDevice Create(ObjectiveCObject layer, ObjectiveCReference? device)
    {
        if (device is null)
        {
            throw new InvalidOperationException("The machine has no GPU Metal can use.");
        }

        using var pool = AutoreleasePoolScope.Push();
        var holds = new ObjectiveCRuntimeHolds();
        var queue = ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(device.Object, Selectors.NewCommandQueue).ToPointer());
        if (queue is null)
        {
            device.Dispose();
            throw new InvalidOperationException("Metal made no command queue.");
        }

        var kept = ObjectiveCReference.Keep(holds, layer.ToPointer());
        return DisposeOnFailure.Run(new MetalDevice(holds, kept, device, MetalClasses.Lookup(), queue), static made => made.Build());
    }

    /// <summary>Releases the textures of tiles that were disposed since the last frame.</summary>
    /// <param name="retired">The textures.</param>
    public static void ReleaseRetired(ConcurrentQueue<ObjectiveCReference> retired)
    {
        ArgumentNullException.ThrowIfNull(retired);
        while (retired.TryDequeue(out var texture))
        {
            texture.Dispose();
        }
    }

    /// <summary>Compiles the shaders and makes the pipeline with premultiplied alpha blending.</summary>
    /// <param name="holds">Gives the pipeline back.</param>
    /// <param name="device">The GPU.</param>
    /// <param name="shaders">The shader source, with a vertexMain and a fragmentMain function.</param>
    /// <returns>The pipeline state.</returns>
    /// <exception cref="InvalidOperationException">Metal rejected the shaders or the pipeline.</exception>
    public static ObjectiveCReference CreatePipeline(IObjectiveCHolds holds, ObjectiveCObject device, string shaders)
    {
        ArgumentNullException.ThrowIfNull(shaders);
        using var pool = AutoreleasePoolScope.Push();
        var classes = MetalClasses.Lookup();
        using var source = FoundationStrings.Create(holds, shaders);
        using var options = MetalObjects.New(holds, classes.CompileOptions);
        var library = ObjectiveCMessages.Send(device, Selectors.NewLibraryWithSource, ObjectiveCReference.ObjectOf(source), ObjectiveCReference.ObjectOf(options), out var error);
        using var ownedLibrary = ObjectiveCReference.Adopt(holds, library.ToPointer())
            ?? throw new InvalidOperationException($"Metal rejected the compositor shaders: {FoundationStrings.Read(ObjectiveCMessages.Send(error, Selectors.LocalizedDescription))}");
        using var vertex = Function(holds, library, MetalShaderSource.VertexFunction);
        using var fragment = Function(holds, library, MetalShaderSource.FragmentFunction);
        using var descriptor = MetalRequired.Made(MetalObjects.New(holds, classes.RenderPipelineDescriptor), "pipeline descriptor");
        ObjectiveCMessages.SendVoid(descriptor.Object, Selectors.SetVertexFunction, ObjectiveCReference.ObjectOf(vertex));
        ObjectiveCMessages.SendVoid(descriptor.Object, Selectors.SetFragmentFunction, ObjectiveCReference.ObjectOf(fragment));
        var attachment = MetalObjects.FirstColorAttachment(descriptor.Object);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetPixelFormat, (nuint)MetalPixelFormat.Bgra8Unorm);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetBlendingEnabled, true);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetSourceRgbBlendFactor, (nuint)MetalBlendFactor.One);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetSourceAlphaBlendFactor, (nuint)MetalBlendFactor.One);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetDestinationRgbBlendFactor, (nuint)MetalBlendFactor.OneMinusSourceAlpha);
        ObjectiveCMessages.SendVoid(attachment, Selectors.SetDestinationAlphaBlendFactor, (nuint)MetalBlendFactor.OneMinusSourceAlpha);
        return Made(ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(device, Selectors.NewRenderPipelineState, descriptor.Object, out _).ToPointer()));
    }

    /// <summary>Checks that Metal made the pipeline.</summary>
    /// <param name="pipeline">The pipeline state, or <see langword="null"/> when Metal rejected it.</param>
    /// <returns>The pipeline state.</returns>
    /// <exception cref="InvalidOperationException">Metal rejected the pipeline.</exception>
    public static ObjectiveCReference Made(ObjectiveCReference? pipeline) =>
        pipeline ?? throw new InvalidOperationException("Metal rejected the compositor pipeline.");

    /// <summary>Checks that Metal made a texture to draw a fading layer into.</summary>
    /// <param name="texture">The texture, or <see langword="null"/> when Metal made none.</param>
    /// <returns>The texture.</returns>
    /// <exception cref="InvalidOperationException">Metal made no texture.</exception>
    public static ObjectiveCReference MadeLayer(ObjectiveCReference? texture) =>
        texture ?? throw new InvalidOperationException("Metal made no texture to draw a fading layer into.");

    /// <summary>Gets the clear colour of a run, as Metal takes it, from a colour in 0xAARRGGBB.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns>The premultiplied colour with each channel from 0 to 1.</returns>
    public static MetalClearColor ClearColorOf(uint argb)
    {
        var color = PremultipliedColor.FromArgb(argb);
        return new(
            ((color >> RedShift) & ChannelMask) / ChannelMax,
            ((color >> GreenShift) & ChannelMask) / ChannelMax,
            (color & ChannelMask) / ChannelMax,
            (color >> AlphaShift) / ChannelMax);
    }

    /// <summary>Looks for a finished frame that found the GPU gone, without waiting for any.</summary>
    /// <returns><see langword="true"/> when the device is lost.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool LookForLoss() => _ring.LookForLoss(default(ObjectiveCFences));

    /// <inheritdoc/>
    public void Dispose()
    {
        // The frames still on the GPU finish first, so nothing they read is released under them.
        _ring.Drain(default(ObjectiveCFences));
        _fadeTexture?.Dispose();
        _frameTexture?.Dispose();
        foreach (var buffer in _vertexBuffers)
        {
            buffer?.Dispose();
        }

        _white?.Dispose();
        _linear?.Dispose();
        _nearest?.Dispose();
        _pipeline?.Dispose();
        _queue.Dispose();
        _attachment.Dispose();
        _pass.Dispose();
        _layer?.Dispose();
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
            ObjectiveCMessages.SendVoid(_layer.Object, Selectors.SetDrawableSize, new CoreGraphicsSize(width, height));
            return;
        }

        // Pools pop in the reverse order they were pushed, and a pool that is never popped keeps what it holds, so a failure still pops.
        using var pool = AutoreleasePoolScope.Push();
        _frameTexture = CreateTexture(width, height, MetalTextureUsage.RenderTarget | MetalTextureUsage.ShaderRead)
            ?? throw new InvalidOperationException($"Metal made no {width} by {height} frame texture.");
    }

    /// <summary>Uploads what changed, draws the runs of a frame and presents it.</summary>
    /// <param name="quads">The quads of the frame.</param>
    public void DrawFrame(QuadBatcher<MetalTileSurface> quads)
    {
        ArgumentNullException.ThrowIfNull(quads);

        // Nothing to draw into before the first size.
        if (Width <= 0 || Height <= 0 || (_layer is null && _frameTexture is null))
        {
            return;
        }

        // The drawable and the command buffer are autoreleased, so each frame has its own pool.
        using var pool = AutoreleasePoolScope.Push();
        var fences = default(ObjectiveCFences);

        // The frame that last used this slot's buffers must be done before the CPU writes them again
        // (https://developer.apple.com/documentation/metal/synchronizing-cpu-and-gpu-work).
        _ring.Acquire(in fences);
        UploadTiles(quads.Batches, in fences);
        UploadVertices(quads.Vertices);

        // A drawable is taken as late as Apple advises (https://developer.apple.com/library/archive/documentation/3DDrawing/Conceptual/MTLBestPracticesGuide/Drawables.html):
        // the uploads above need none, and nextDrawable blocks while the layer's drawables are all in use.
        var drawable = _layer is not null ? NativeMethods.Send(_layer.Object.ToPointer(), Selectors.NextDrawable.ToPointer()) : 0;
        if (_layer is not null && drawable == 0)
        {
            // Metal gives no drawable when the layer is invalid or none came free in a second: the frame is skipped.
            return;
        }

        EncodeAndCommit(quads.Batches, drawable, in fences);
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

        using var pool = AutoreleasePoolScope.Push();

        // Waiting on an empty command buffer waits for the frame before it, because the queue runs its buffers in order.
        var commands = ObjectiveCMessages.Send(_queue.Object, Selectors.CommandBuffer);
        if (commands.IsNone)
        {
            throw new InvalidOperationException("Metal made no command buffer.");
        }

        if (ObjectiveCMessages.SendUnsigned(_frameTexture.Object, Selectors.StorageMode) == (nuint)MetalStorageMode.Managed)
        {
            var blit = ObjectiveCMessages.Send(commands, Selectors.BlitCommandEncoder);
            if (blit.IsNone)
            {
                throw new InvalidOperationException("Metal made no blit encoder.");
            }

            ObjectiveCMessages.SendVoid(blit, Selectors.SynchronizeResource, _frameTexture.Object);
            ObjectiveCMessages.SendVoid(blit, Selectors.EndEncoding);
        }

        ObjectiveCMessages.SendVoid(commands, Selectors.Commit);
        ObjectiveCMessages.SendVoid(commands, Selectors.WaitUntilCompleted);
        MetalObjects.Read(_frameTexture.Object, destination, (nuint)(Width * BytesPerPixel), MetalRegion.Whole(Width, Height));
    }

    /// <summary>Gets the handle of an object for a call that takes one, or 0 for none.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The handle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static nint HandleOf(ObjectiveCReference? value) => ObjectiveCReference.ObjectOf(value).ToPointer();

    /// <summary>Makes a shader function.</summary>
    /// <param name="holds">Gives the function back.</param>
    /// <param name="library">The compiled library.</param>
    /// <param name="name">The function's name.</param>
    /// <returns>The function, or <see langword="null"/> when the library has none of that name.</returns>
    private static ObjectiveCReference? Function(IObjectiveCHolds holds, ObjectiveCObject library, string name)
    {
        using var text = FoundationStrings.Create(holds, name);
        return ObjectiveCReference.Adopt(holds, ObjectiveCMessages.Send(library, Selectors.NewFunctionWithName, ObjectiveCReference.ObjectOf(text)).ToPointer());
    }

    /// <summary>Makes a BGRA texture on this device.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="usage">How the texture is used.</param>
    /// <returns>The texture, or <see langword="null"/> when Metal made none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private ObjectiveCReference? CreateTexture(int width, int height, MetalTextureUsage usage) =>
        MetalObjects.CreateTexture(_holds, _device.Object, _classes, width, height, usage);

    /// <summary>
    /// Starts a render pass on a target and binds what every run shares. A pass starts with no texture or sampler bound and the scissor
    /// over the whole target.
    /// </summary>
    /// <param name="commands">The command buffer.</param>
    /// <param name="target">The handle of the texture drawn into.</param>
    /// <param name="clear">The colour the pass starts from, as 0xAARRGGBB, or <see langword="null"/> to keep what the target holds.</param>
    private void StartPass(nint commands, nint target, uint? clear)
    {
        var attachment = _attachment.Object.ToPointer();
        NativeMethods.SendVoid(attachment, Selectors.SetTexture.ToPointer(), target);
        NativeMethods.SendVoidUnsigned(attachment, Selectors.SetLoadAction.ToPointer(), (nuint)(clear is null ? MetalLoadAction.Load : MetalLoadAction.Clear));
        if (clear is { } argb)
        {
            NativeMethods.SendClearColor(attachment, Selectors.SetClearColor.ToPointer(), ClearColorOf(argb));
        }

        var encoder = NativeMethods.Send(commands, Selectors.RenderCommandEncoder.ToPointer(), _pass.Object.ToPointer());
        Span<float> scale = stackalloc float[FrameConstantsFloats];
        scale[0] = ClipSpan / Width;
        scale[1] = ClipSpan / Height;
        NativeMethods.SendVoid(encoder, Selectors.SetRenderPipelineState.ToPointer(), HandleOf(_pipeline));
        NativeMethods.SendVertexBuffer(encoder, Selectors.SetVertexBuffer.ToPointer(), HandleOf(_vertexBuffers[_ring.Slot]), 0, 0);
        NativeMethods.SendVertexBytes(encoder, Selectors.SetVertexBytes.ToPointer(), scale, FrameConstantsFloats * sizeof(float), FrameConstantsIndex);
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
        NativeMethods.SendVoid(_encoder, Selectors.EndEncoding.ToPointer());
        StartPass(commands, target, clear);
    }

    /// <summary>
    /// Encodes every run in order. A pass can only clear as it starts, so a clear ends the pass and starts another, and a fading layer
    /// is drawn in a pass of its own before the frame is taken up again.
    /// </summary>
    /// <param name="commands">The command buffer.</param>
    /// <param name="target">The handle of the frame's texture.</param>
    /// <param name="batches">The runs of the frame.</param>
    /// <param name="drawable">Whether the target is a drawable of a layer.</param>
    private void Encode(nint commands, nint target, ReadOnlySpan<QuadBatch<MetalTileSurface>> batches, bool drawable)
    {
        // A frame that starts with a clear draws it as its first pass starts.
        var clears = !batches.IsEmpty && batches[0].IsClear;
        StartPass(commands, target, FirstPassClear.Of(drawable, clears ? batches[0].Color : null));
        var current = target;
        for (var i = clears ? 1 : 0; i < batches.Length; i++)
        {
            ref readonly var batch = ref batches[i];
            if (batch.Layer == QuadLayer.Begin)
            {
                _fadeTexture ??= MadeLayer(CreateTexture(Width, Height, MetalTextureUsage.RenderTarget | MetalTextureUsage.ShaderRead));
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

        NativeMethods.SendVoid(_encoder, Selectors.EndEncoding.ToPointer());
    }

    /// <summary>Encodes the runs of a frame into a command buffer, commits it and hands it to the ring.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="batches">The runs of the frame.</param>
    /// <param name="drawable">The handle of the layer's drawable, or 0 when the frame goes to a texture.</param>
    /// <param name="fences">Asks the GPU.</param>
    private void EncodeAndCommit<TFences>(ReadOnlySpan<QuadBatch<MetalTileSurface>> batches, nint drawable, in TFences fences)
        where TFences : struct, ICommandFences
    {
        var commands = NativeMethods.Send(_queue.Object.ToPointer(), Selectors.CommandBuffer.ToPointer());
        if (commands == 0)
        {
            // The queue gave no command buffer, so the frame is skipped; a message to nil would otherwise draw nothing silently.
            return;
        }

        var target = drawable != 0 ? NativeMethods.Send(drawable, Selectors.Texture.ToPointer()) : HandleOf(_frameTexture);
        Encode(commands, target, batches, drawable != 0);
        if (drawable != 0)
        {
            NativeMethods.SendVoid(commands, Selectors.PresentDrawable.ToPointer(), drawable);
        }

        NativeMethods.SendVoid(commands, Selectors.Commit.ToPointer());

        // The frame's pool pops after this and the command buffer is autoreleased, so the ring takes its own hold on it.
        _ring.Submit(in fences, commands);
    }

    /// <summary>Makes the pipeline, the samplers and the white texture, and points the layer at the GPU.</summary>
    /// <exception cref="InvalidOperationException">Metal rejected the shaders or the pipeline.</exception>
    private void Build()
    {
        var device = _device.Object;
        _pipeline = CreatePipeline(_holds, device, MetalShaderSource.Text);
        _nearest = MetalObjects.CreateSampler(_holds, device, _classes, MetalSamplerFilter.Nearest);
        _linear = MetalObjects.CreateSampler(_holds, device, _classes, MetalSamplerFilter.Linear);
        _white = CreateTexture(1, 1, MetalTextureUsage.None);
        var white = uint.MaxValue;
        if (_white is not null)
        {
            MetalObjects.Replace(_white.Object, MetalRegion.Whole(1, 1), MemoryMarshal.AsBytes(new ReadOnlySpan<uint>(in white)), sizeof(uint));
        }

        if (_layer is null)
        {
            return;
        }

        var layer = _layer.Object;
        ObjectiveCMessages.SendVoid(layer, Selectors.SetDevice, device);
        ObjectiveCMessages.SendVoid(layer, Selectors.SetPixelFormat, (nuint)MetalPixelFormat.Bgra8Unorm);
        ObjectiveCMessages.SendVoid(layer, Selectors.SetFramebufferOnly, true);
    }

    /// <summary>Makes the texture of every tile in the frame that has none and uploads the pixels of the tiles that changed.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="batches">The runs of the frame.</param>
    /// <param name="fences">Asks the GPU.</param>
    private void UploadTiles<TFences>(ReadOnlySpan<QuadBatch<MetalTileSurface>> batches, in TFences fences)
        where TFences : struct, ICommandFences
    {
        foreach (ref readonly var batch in batches)
        {
            // A tile disposed since it was recorded is not uploaded; its run is skipped when drawn.
            if (batch.Tile is not { IsDisposed: false } tile)
            {
                continue;
            }

            // A texture another backend made belongs to its device, so this one makes its own and fills it.
            var isNew = !tile.IsUploadedBy(Retired) || tile.Texture is null;
            if (isNew)
            {
                tile.LastUsedSerial = 0;
                var made = CreateTexture(tile.Width, tile.Height, MetalTextureUsage.None);

                // A tile disposed meanwhile has already retired the texture.
                if (made is null || !tile.TryAttach(made, Retired))
                {
                    continue;
                }
            }

            if (tile.Texture is { } texture)
            {
                UploadPixels(tile, texture, isNew, in fences);
            }

            tile.LastUsedSerial = _ring.NextSerial;
        }
    }

    /// <summary>Copies a changed tile's pixels into its texture once the GPU is done with the texture.</summary>
    /// <typeparam name="TFences">The type that asks the GPU.</typeparam>
    /// <param name="tile">The tile.</param>
    /// <param name="texture">The tile's texture.</param>
    /// <param name="isNew">Whether the texture was just made, so it holds nothing yet.</param>
    /// <param name="fences">Asks the GPU.</param>
    private void UploadPixels<TFences>(MetalTileSurface tile, ObjectiveCReference texture, bool isNew, in TFences fences)
        where TFences : struct, ICommandFences
    {
        // The lease keeps the pixels out of the pool if the tile is disposed on another thread during the copy.
        if (!tile.TryLease(out var pixels))
        {
            return;
        }

        try
        {
            // Taking the dirty flag clears it, so a tile drawn twice in one frame is uploaded only the first time.
            if (!tile.TakeDirty() && !isNew)
            {
                return;
            }

            // replaceRegion copies at once on the CPU and "doesn't synchronize against any GPU memory operations to the texture"
            // (https://developer.apple.com/documentation/metal/mtltexture/replace(region:mipmaplevel:withbytes:bytesperrow:)),
            // so the last frame that sampled this texture must have finished.
            _ring.WaitFor(in fences, tile.LastUsedSerial);

            MetalObjects.Replace(texture.Object, MetalRegion.Whole(tile.Width, tile.Height), pixels, (nuint)tile.Stride);
        }
        finally
        {
            tile.EndLease();
        }
    }

    /// <summary>Copies the frame's vertices into the vertex buffer of the frame's slot, making a larger buffer when they do not fit.</summary>
    /// <param name="vertices">The vertices.</param>
    /// <exception cref="InvalidOperationException">Metal made no buffer.</exception>
    private void UploadVertices(ReadOnlySpan<QuadVertex> vertices)
    {
        var slot = _ring.Slot;
        _ = GrowableBuffer.Ensure(ref _vertexBuffers[slot], ref _vertexCapacities[slot], vertices.Length, new VertexBufferFactory(_holds, _device.Object, VertexBufferOptions));
        MetalObjects.Write(ObjectiveCReference.ObjectOf(_vertexBuffers[slot]), vertices);
    }

    /// <summary>Limits drawing to a rectangle of the frame, or lets it reach the whole frame.</summary>
    /// <param name="encoder">The render command encoder.</param>
    /// <param name="clip">The rectangle in frame pixels, or <see langword="null"/> for the whole frame.</param>
    private void SetScissor(nint encoder, LayoutRect? clip)
    {
        var pixels = clip is { } area ? PixelClip.Of(area, Width, Height) : new PixelClip(0, 0, Width, Height);
        NativeMethods.SendScissor(encoder, Selectors.SetScissorRect.ToPointer(), new((nuint)pixels.Left, (nuint)pixels.Top, (nuint)pixels.Width, (nuint)pixels.Height));
    }

    /// <summary>Draws one run, changing the scissor, texture and sampler only when it needs different ones.</summary>
    /// <param name="batch">The run.</param>
    private void DrawRun(in QuadBatch<MetalTileSurface> batch)
    {
        var texture = TextureOf(batch);

        // A tile that was disposed, or got no texture, draws nothing: sampling the white texture would paint a white box.
        if (texture == 0)
        {
            return;
        }

        if (PixelClip.Changed(_boundClip, batch.Clip))
        {
            SetScissor(_encoder, batch.Clip);
            _boundClip = batch.Clip;
        }

        if (texture != _boundTexture)
        {
            NativeMethods.SendVoidAtIndex(_encoder, Selectors.SetFragmentTexture.ToPointer(), texture, FragmentSlot);
            _boundTexture = texture;
        }

        var sampler = HandleOf(batch.Smooth ? _linear : _nearest);
        if (sampler != _boundSampler)
        {
            NativeMethods.SendVoidAtIndex(_encoder, Selectors.SetFragmentSamplerState.ToPointer(), sampler, FragmentSlot);
            _boundSampler = sampler;
        }

        NativeMethods.SendDraw(_encoder, Selectors.DrawPrimitives.ToPointer(), (nuint)MetalPrimitiveType.Triangle, (nuint)batch.First, (nuint)batch.Count);
    }

    /// <summary>Gets the texture a run samples: the layer for the quad that closes it, the run's tile, or white for a fill.</summary>
    /// <param name="batch">The run.</param>
    /// <returns>The handle of the texture, or 0 for a tile that has none.</returns>
    private nint TextureOf(in QuadBatch<MetalTileSurface> batch)
    {
        if (batch.Layer == QuadLayer.End)
        {
            return HandleOf(_fadeTexture);
        }

        return batch.Tile is { } tile ? HandleOf(tile.Texture) : HandleOf(_white);
    }
}
