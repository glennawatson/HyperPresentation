// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Metal.ObjectiveC;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Metal;

/// <summary>
/// Draws frames on the GPU with Metal. A frame's quads are gathered into one vertex array as they are asked for, then copied to the
/// GPU once and drawn in runs that share a texture. Every method must run on one thread.
/// </summary>
[DebuggerDisplay("MetalRenderBackend: {Size}")]
public sealed class MetalRenderBackend : IRenderBackend, IQuadFrameTarget<MetalTileSurface>
{
    /// <summary>The quads of the current frame.</summary>
    private readonly QuadBatcher<MetalTileSurface> _quads = new();

    /// <summary>The Metal objects.</summary>
    private readonly MetalDevice _device;

    /// <summary>The pass handed out for every frame, so a frame allocates nothing. It is made on the first frame.</summary>
    private QuadFramePass<MetalTileSurface>? _pass;

    /// <summary>One once the backend is disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="MetalRenderBackend"/> class that draws into a texture, which tests read back.</summary>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use, or Metal rejected the shaders.</exception>
    public MetalRenderBackend()
        : this(ObjectiveCObject.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MetalRenderBackend"/> class.</summary>
    /// <param name="layer">The CAMetalLayer frames are shown in, or none to draw into a texture.</param>
    /// <exception cref="InvalidOperationException">The machine has no GPU Metal can use, or Metal rejected the shaders.</exception>
    public MetalRenderBackend(ObjectiveCObject layer)
    {
        _device = MetalDevice.Create(layer);
        Surfaces = new MetalSurfaceFactory(_device.Retired);
    }

    /// <inheritdoc/>
    public RenderBackendKind Kind => RenderBackendKind.Metal;

    /// <inheritdoc/>
    public IRenderSurfaceFactory Surfaces { get; }

    /// <inheritdoc/>
    public bool IsAlive => Volatile.Read(ref _disposed) == 0 && !_device.LookForLoss();

    /// <summary>Gets the current frame size in pixels.</summary>
    public SurfaceSize Size { get; private set; }

    /// <summary>Gets the quads of the frame being drawn.</summary>
    public QuadBatcher<MetalTileSurface> Quads => _quads;

    /// <inheritdoc/>
    public void Resize(in SurfaceSize size)
    {
        ThrowIfDisposed();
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
        ThrowIfDisposed();
        _quads.Reset();
        return _pass ??= new(this);
    }

    /// <summary>Reads the frame just drawn as premultiplied BGRA with the top line first, the layout the CPU backend uses. Only a backend made without a layer can be read.</summary>
    /// <param name="destination">Receives the pixels. It must hold at least width * height * 4 bytes.</param>
    public void ReadPixels(Span<byte> destination)
    {
        ThrowIfDisposed();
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

        MetalDevice.ReleaseRetired(_device.Retired);
        _device.Dispose();

        // Disposing a pass presents its frame, which does nothing once the backend is disposed.
        _pass?.Dispose();
    }

    /// <summary>Draws the gathered runs and finishes the frame.</summary>
    public void Present()
    {
        if (Size.IsEmpty || !IsAlive)
        {
            return;
        }

        MetalDevice.ReleaseRetired(_device.Retired);
        _quads.EndLayer();
        _device.DrawFrame(_quads);
    }

    /// <summary>Throws when the backend is disposed. A lost device still takes calls, which do nothing on it.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
}
