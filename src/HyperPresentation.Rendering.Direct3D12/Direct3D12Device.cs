// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Windowing;
using HResult = HyperPresentation.Rendering.Direct3D12.Interop.HResult;

namespace HyperPresentation.Rendering.Direct3D12;

/// <summary>
/// The Direct3D 12 device, its queue, the command list a frame is recorded in, and where frames go: the swap chain of a window, or a
/// texture that tests read back. The real GPU is tried first and Windows' own software rasteriser second, so the backend starts on any
/// machine. A frame ends by waiting for the GPU, so everything a frame used is free again when the next one starts.
/// </summary>
[DebuggerDisplay("Direct3D12Device: {Width} x {Height}, window {HasWindow}")]
public sealed class Direct3D12Device : IDisposable
{
    /// <summary>The state of a texture a pixel shader reads.</summary>
    /// <remarks>Internal: a native resource state value that, as a public const, would be copied into callers.</remarks>
    internal const uint StatePixelResource = 0x80;

    /// <summary>The state of a resource that is copied to.</summary>
    /// <remarks>Internal: a native resource state value that, as a public const, would be copied into callers.</remarks>
    internal const uint StateCopyDestination = 0x400;

    /// <summary>What a failed Close reports.</summary>
    private const string CloseAction = "close the command list";

    /// <summary>What a failed Reset of the command allocator reports.</summary>
    private const string ResetAllocatorAction = "reset the command allocator";

    /// <summary>What a failed Reset of the command list reports.</summary>
    private const string ResetListAction = "reset the command list";

    /// <summary>The lowest feature level a device must have, 11.0.</summary>
    private const uint MinimumFeatureLevel = 0xB000;

    /// <summary>The number of buffers of the flip model swap chain.</summary>
    private const int BufferCount = 2;

    /// <summary>The DXGI usage of a buffer that is drawn into.</summary>
    private const uint RenderTargetOutput = 0x20;

    /// <summary>The swap effect that flips buffers and drops the old contents.</summary>
    private const uint FlipDiscard = 4;

    /// <summary>The window association flag that stops DXGI from switching to full screen on Alt+Enter.</summary>
    private const uint NoAltEnter = 2;

    /// <summary>The descriptor heap type of render target views.</summary>
    private const uint RenderTargetHeapType = 2;

    /// <summary>The heap type of memory only the GPU uses.</summary>
    private const uint HeapDefault = 1;

    /// <summary>The heap type of memory the CPU writes and the GPU reads.</summary>
    private const uint HeapUpload = 2;

    /// <summary>The heap type of memory the GPU writes and the CPU reads.</summary>
    private const uint HeapReadback = 3;

    /// <summary>The resource dimension of a buffer.</summary>
    private const uint DimensionBuffer = 1;

    /// <summary>The resource dimension of a two dimensional texture.</summary>
    private const uint DimensionTexture2D = 3;

    /// <summary>The layout of a buffer.</summary>
    private const uint LayoutRowMajor = 1;

    /// <summary>The resource flag that allows drawing into a texture.</summary>
    private const uint AllowRenderTarget = 1;

    /// <summary>The state of a buffer the GPU only reads, which an upload heap requires.</summary>
    private const uint StateGenericRead = 0xAC3;

    /// <summary>The state of a resource the swap chain shows.</summary>
    private const uint StatePresent = 0;

    /// <summary>The state of a resource that is drawn into.</summary>
    private const uint StateRenderTarget = 4;

    /// <summary>The state of a resource that is copied from.</summary>
    private const uint StateCopySource = 0x800;

    /// <summary>The barrier subresource value that means every subresource.</summary>
    private const uint AllSubresources = 0xFFFFFFFF;

    /// <summary>The texture copy location type of a subresource index.</summary>
    private const uint CopySubresource = 0;

    /// <summary>The texture copy location type of a placed footprint in a buffer.</summary>
    private const uint CopyFootprint = 1;

    /// <summary>The row pitch Direct3D 12 requires of a texture copy, in bytes.</summary>
    private const int PitchAlignment = 256;

    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>How long to wait for the GPU, in milliseconds, before the device counts as hung.</summary>
    private const uint WaitMilliseconds = 10_000;

    /// <summary>
    /// A DXGI factory that is never released, so that the graphics drivers stay loaded however often devices are made and dropped.
    /// Some drivers take a process-wide resource each time they are loaded and never give it back. It holds no device, so a removed
    /// device can still be made again.
    /// </summary>
    private static readonly Lazy<nint> DriverPin = new(static () =>
    {
        var factoryId = Guids.Factory;

        // A failed call leaves no factory, and then there is nothing to hold.
        _ = NativeMethods.CreateFactory(0, in factoryId, out var factory);
        return factory;
    });

    /// <summary>The GPU resources behind the two back buffers, or the frame texture in the first entry.</summary>
    private readonly Direct3DObjectHandle[] _targets = [Direct3DObjectHandle.None, Direct3DObjectHandle.None];

    /// <summary>The lowest feature level an adapter must have.</summary>
    private readonly uint _featureLevel;

    /// <summary>The window frames go to, or 0, as the constructor was given it.</summary>
    private readonly nint _window;

    /// <summary>Why the last adapter was rejected.</summary>
    private string _failure = string.Empty;

    /// <summary>The IDXGIFactory4.</summary>
    private Direct3DInterface<IDXGIFactory4>? _factory;

    /// <summary>The ID3D12Device.</summary>
    private Direct3DInterface<ID3D12Device>? _device;

    /// <summary>The ID3D12CommandQueue.</summary>
    private Direct3DInterface<ID3D12CommandQueue>? _queue;

    /// <summary>The ID3D12CommandAllocator.</summary>
    private Direct3DInterface<ID3D12CommandAllocator>? _allocator;

    /// <summary>The ID3D12GraphicsCommandList.</summary>
    private Direct3DInterface<ID3D12GraphicsCommandList>? _list;

    /// <summary>The ID3D12Fence.</summary>
    private Direct3DInterface<ID3D12Fence>? _fence;

    /// <summary>The ID3D12DescriptorHeap of render target views.</summary>
    private Direct3DInterface<ID3D12DescriptorHeap>? _targetHeap;

    /// <summary>The IDXGISwapChain3, or <see langword="null"/> when frames go to a texture.</summary>
    private Direct3DInterface<IDXGISwapChain3>? _swapChain;

    /// <summary>The ID3D12Resource buffer the CPU reads a frame back from.</summary>
    private Direct3DInterface<ID3D12Resource>? _readBack;

    /// <summary>The ID3D12Resource texture a fading layer is drawn into, made the first time a frame of this size fades.</summary>
    private Direct3DObjectHandle _layer = Direct3DObjectHandle.None;

    /// <summary>The event that is set when the fence reaches a value.</summary>
    private nint _fenceEvent;

    /// <summary>The last value the queue was asked to signal.</summary>
    private ulong _fenceValue;

    /// <summary>The CPU address of the first render target view.</summary>
    private nuint _targetStart;

    /// <summary>The bytes between two render target views.</summary>
    private uint _targetStride;

    /// <summary>The bytes per row of the read back buffer.</summary>
    private int _readPitch;

    /// <summary>One once DXGI reported that the device was removed or reset, after which nothing can be drawn with it.</summary>
    private int _lost;

    /// <summary>The back buffer the frame being drawn goes to.</summary>
    private int _index;

    /// <summary>Initializes a new instance of the <see cref="Direct3D12Device"/> class.</summary>
    /// <param name="window">The window handle, or 0 to draw into a texture.</param>
    /// <exception cref="InvalidOperationException">No Direct3D 12 device could be made.</exception>
    /// <exception cref="PlatformNotSupportedException">The process is not a 64 bit process.</exception>
    public Direct3D12Device(nint window)
        : this(window, MinimumFeatureLevel)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Direct3D12Device"/> class on an adapter with a feature level.</summary>
    /// <param name="window">The window handle, or 0 to draw into a texture.</param>
    /// <param name="featureLevel">The lowest D3D_FEATURE_LEVEL an adapter must have.</param>
    /// <exception cref="InvalidOperationException">No Direct3D 12 device could be made.</exception>
    /// <exception cref="PlatformNotSupportedException">The process is not a 64 bit process.</exception>
    /// <remarks>Internal so the tests can ask for a feature level that no adapter has.</remarks>
    internal Direct3D12Device(nint window, uint featureLevel)
    {
        _featureLevel = featureLevel;
        _window = window;

        // The interop structures hold pointers as 64 bit numbers.
        SixtyFourBitProcess.Require();
        _ = DriverPin.Value;

        // Checked once here, before any adapter is tried, so no device is made and thrown away for a window that is gone. DXVK and
        // vkd3d-proton make a swap chain for a handle that is no window, which Windows refuses.
        if (window != 0 && !Win32WindowHandle.Exists(window))
        {
            throw new InvalidOperationException("No Direct3D 12 device could be made: the window does not exist.");
        }

        if (!TryEitherAdapter())
        {
            throw new InvalidOperationException($"No Direct3D 12 device could be made: {_failure}");
        }
    }

    /// <summary>Gets the device.</summary>
    /// <exception cref="ObjectDisposedException">The device is disposed.</exception>
    public ID3D12Device Device => _device?.Value ?? throw new ObjectDisposedException(nameof(Direct3D12Device));

    /// <summary>Gets the command list of the frame being recorded.</summary>
    /// <exception cref="ObjectDisposedException">The device is disposed.</exception>
    public ID3D12GraphicsCommandList List => _list?.Value ?? throw new ObjectDisposedException(nameof(Direct3D12Device));

    /// <summary>Gets a value indicating whether frames have a target, which is false while the frame has no size.</summary>
    public bool HasTarget => !_targets[0].IsInvalid;

    /// <summary>Gets a value indicating whether frames go to a window.</summary>
    public bool HasWindow => _swapChain is not null;

    /// <summary>Gets a value indicating whether the device was removed or reset, so every later call on it fails and the backend has to be made again.</summary>
    public bool IsLost => Volatile.Read(ref _lost) != 0;

    /// <summary>Gets the frame width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets the frame height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Gets the texture a fading layer is drawn into, which shaders read between layers, or an invalid handle before <see cref="EnsureLayer"/>.</summary>
    public Direct3DObjectHandle Layer => _layer;

    /// <summary>Gets the CPU descriptor of the render target of the frame being recorded. It stays internal as it is a raw native address.</summary>
    internal nuint Target => _targetStart + (nuint)(_index * (int)_targetStride);

    /// <summary>
    /// Gets the CPU descriptor of the render target of the fading layer, which follows those of the frame buffers. It stays internal as
    /// it is a raw native address.
    /// </summary>
    internal nuint LayerTarget => _targetStart + (nuint)(BufferCount * (int)_targetStride);

    /// <summary>Gets the ID3D12Device. It stays internal as it is a raw native address, which the tests use to force a removal.</summary>
    internal nint DevicePointer => _device!.ToPointer();

    /// <summary>Rounds a size up to a multiple of a power of two.</summary>
    /// <param name="value">The size.</param>
    /// <param name="alignment">The alignment, a power of two.</param>
    /// <returns>The rounded size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int AlignUp(int value, int alignment) => (value + alignment - 1) & ~(alignment - 1);

    /// <summary>Checks that Windows made the event the fence signals.</summary>
    /// <param name="made">What CreateEvent returned: 0 when it failed.</param>
    /// <returns>The event.</returns>
    /// <exception cref="InvalidOperationException">Windows could not make the event.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static nint FenceEvent(nint made) => made != 0 ? made : throw new InvalidOperationException("Windows could not make the fence event.");

    /// <summary>Checks that the wait for the fence ended because the GPU finished.</summary>
    /// <param name="result">What WaitForSingleObject returned: 0 when the event was signalled.</param>
    /// <exception cref="InvalidOperationException">The GPU did not finish in time, or the wait failed.</exception>
    public static void Waited(uint result)
    {
        if (result != 0)
        {
            throw new InvalidOperationException("The GPU did not finish the frame in time.");
        }
    }

    /// <summary>Runs a wait for the GPU, giving up when the device is hung or removed, as it may be while it is disposed.</summary>
    /// <typeparam name="TState">The type of what the wait needs.</typeparam>
    /// <param name="state">What the wait needs.</param>
    /// <param name="wait">The wait.</param>
    /// <returns><see langword="true"/> when the GPU finished; <see langword="false"/> when the wait gave up.</returns>
    public static bool WaitOrGiveUp<TState>(TState state, Action<TState> wait)
    {
        try
        {
            wait(state);
            return true;
        }
        catch (InvalidOperationException)
        {
            // A hung or removed device cannot be waited for, and the objects are released regardless.
            return false;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_queue is not null && _fence is not null)
        {
            // The GPU may still run the last frame, and releasing what it uses would crash the driver.
            TryWaitIdle();
        }

        ReleaseObjects();
    }

    /// <summary>Makes the frame target again for a new size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make the target.</exception>
    public void Resize(int width, int height)
    {
        WaitIdle();
        ReleaseTargets();
        Width = width;
        Height = height;
        if (width <= 0 || height <= 0 || IsLost)
        {
            return;
        }

        if (_swapChain is { } swapChain)
        {
            BindWindowBuffers(swapChain.Value.ResizeBuffers(0, (uint)width, (uint)height, 0, 0));
            return;
        }

        _targets[0] = CreateTexture(width, height, AllowRenderTarget, StateRenderTarget);
        _readPitch = AlignUp(width * BytesPerPixel, PitchAlignment);
        _readBack = new(CreateBuffer(HeapReadback, (ulong)_readPitch * (ulong)height, StateCopyDestination));
        CreateTargetViews();
    }

    /// <summary>Makes the window's buffers the frame targets after a resize, or records that the device was removed.</summary>
    /// <param name="resized">What resizing the window's buffers returned.</param>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make a target.</exception>
    /// <remarks>Resizes come from the window procedure, so a removed device is recorded rather than thrown out of it.</remarks>
    public void BindWindowBuffers(int resized)
    {
        if (!KeptDevice(resized, "resize the window buffers") || _swapChain is not { } swapChain)
        {
            return;
        }

        var resourceId = Guids.Resource;
        for (var i = 0; i < BufferCount; i++)
        {
            HResult.Check(swapChain.Value.GetBuffer((uint)i, in resourceId, out var buffer), "get a window buffer");
            _targets[i] = new(buffer, ownsHandle: true);
        }

        CreateTargetViews();
    }

    /// <summary>Waits until the fence reaches a value, or records that the device was removed.</summary>
    /// <param name="signalled">What asking the queue to signal the value returned.</param>
    /// <param name="value">The value the queue was asked to signal.</param>
    /// <exception cref="InvalidOperationException">The GPU did not finish in time.</exception>
    public void WaitForFence(int signalled, ulong value)
    {
        var fence = _fence!;

        // A lost device never reaches the value, so there is nothing to wait for.
        if (!KeptDevice(signalled, "signal the fence") || fence.Value.CompletedValue() >= value)
        {
            return;
        }

        AwaitFenceEvent(fence.Value.SetEventOnCompletion(value, _fenceEvent));
    }

    /// <summary>Waits for the event the fence was asked to set, or records that the device was removed.</summary>
    /// <param name="asked">What asking the fence to set the event returned.</param>
    /// <exception cref="InvalidOperationException">The GPU did not finish in time.</exception>
    public void AwaitFenceEvent(int asked)
    {
        if (!KeptDevice(asked, "wait for the GPU"))
        {
            return;
        }

        Waited(NativeMethods.WaitForSingleObject(_fenceEvent, WaitMilliseconds));
    }

    /// <summary>Makes the texture a fading layer is drawn into, the size of the frame, unless this size already has one.</summary>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make the layer.</exception>
    public void EnsureLayer()
    {
        if (!_layer.IsInvalid)
        {
            return;
        }

        _layer = CreateTexture(Width, Height, AllowRenderTarget, StatePixelResource);
        Device.CreateRenderTargetView(_layer.ToPointer(), 0, LayerTarget);
    }

    /// <summary>Records that the layer is drawn into from here on.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OpenLayer() => Transition(_layer, StatePixelResource, StateRenderTarget);

    /// <summary>Records that the layer is read by a shader from here on.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CloseLayer() => Transition(_layer, StateRenderTarget, StatePixelResource);

    /// <summary>Starts recording a frame: the allocator and list start over and a window buffer becomes a render target.</summary>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not start the list.</exception>
    public void BeginFrame()
    {
        _index = _swapChain is { } swapChain ? (int)swapChain.Value.CurrentBackBufferIndex() : 0;
        HResult.Check(_allocator!.Value.Reset(), ResetAllocatorAction);
        HResult.Check(List.Reset(_allocator.ToPointer(), 0), ResetListAction);
        if (_swapChain is not null)
        {
            Transition(_targets[_index], StatePresent, StateRenderTarget);
        }
    }

    /// <summary>Finishes the frame: runs the commands, shows the frame in the window and waits for the GPU.</summary>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not run the frame.</exception>
    public void EndFrame()
    {
        if (_swapChain is not null)
        {
            Transition(_targets[_index], StateRenderTarget, StatePresent);
        }

        HResult.Check(List.Close(), CloseAction);
        Execute();
        if (_swapChain is { } swapChain)
        {
            Shown(swapChain.Value.Present(1, 0));
        }

        // A lost device never signals its fence, so there is nothing to wait for and nothing more to do with it.
        if (!IsLost)
        {
            WaitIdle();
        }
    }

    /// <summary>Reads the frame texture as BGRA with the top line first. Only frames drawn without a window can be read.</summary>
    /// <param name="destination">Receives width * height * 4 bytes.</param>
    /// <exception cref="InvalidOperationException">The frame goes to a window, Direct3D 12 could not read it, or Direct3D 12 gave no address for it.</exception>
    public void ReadPixels(Span<byte> destination)
    {
        if (_swapChain is not null || !HasTarget || _readBack is not { } readBack)
        {
            throw new InvalidOperationException("Only a frame drawn without a window can be read back.");
        }

        HResult.Check(_allocator!.Value.Reset(), ResetAllocatorAction);
        HResult.Check(List.Reset(_allocator.ToPointer(), 0), ResetListAction);
        Transition(_targets[0], StateRenderTarget, StateCopySource);
        var source = new TextureCopyLocation((ulong)_targets[0].ToPointer(), CopySubresource, 0, 0, 0, 0, 0, 0);
        var target = new TextureCopyLocation((ulong)readBack.ToPointer(), CopyFootprint, 0, DxgiFormats.Bgra, (uint)Width, (uint)Height, 1, (uint)_readPitch);
        List.CopyTextureRegion(in target, 0, 0, 0, in source, 0);
        Transition(_targets[0], StateCopySource, StateRenderTarget);
        HResult.Check(List.Close(), CloseAction);
        Execute();
        WaitIdle();

        // The CPU reads the whole buffer, and writes nothing to it.
        var readRange = new MemoryRange(0, (ulong)_readPitch * (ulong)Height);
        HResult.Check(readBack.Value.Map(0, in readRange, out var mapped), "read the frame");
        try
        {
            var rowBytes = Width * BytesPerPixel;
            var rows = MappedMemory.AsSpan((ulong)mapped, ((Height - 1) * _readPitch) + rowBytes, "read the frame");
            for (var row = 0; row < Height; row++)
            {
                rows.Slice(row * _readPitch, rowBytes).CopyTo(destination.Slice(row * rowBytes, rowBytes));
            }
        }
        finally
        {
            var nothingWritten = new MemoryRange(0, 0);
            readBack.Value.Unmap(0, in nothingWritten);
        }
    }

    /// <summary>Records a transition barrier for a resource into the command list.</summary>
    /// <param name="resource">The ID3D12Resource.</param>
    /// <param name="before">The state it is in.</param>
    /// <param name="after">The state it goes to.</param>
    public void Transition(Direct3DObjectHandle resource, uint before, uint after)
    {
        var barrier = new ResourceBarrier(0, 0, (ulong)resource.ToPointer(), AllSubresources, before, after);
        List.ResourceBarrier(1, in barrier);
    }

    /// <summary>Makes a buffer.</summary>
    /// <param name="heapType">Upload, readback or default memory.</param>
    /// <param name="size">The size in bytes.</param>
    /// <param name="state">The state the buffer starts in.</param>
    /// <returns>The ID3D12Resource, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make the buffer.</exception>
    public Direct3DObjectHandle CreateBuffer(uint heapType, ulong size, uint state)
    {
        var heap = new HeapProperties(heapType, 0, 0, 1, 1);
        var description = new ResourceDescription(DimensionBuffer, 0, size, 1, 1, 1, 0, 1, 0, LayoutRowMajor, 0);
        return CreateResource(in heap, in description, state, "make a buffer");
    }

    /// <summary>Makes an upload buffer, which the CPU writes and the GPU reads.</summary>
    /// <param name="size">The size in bytes.</param>
    /// <returns>The ID3D12Resource, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make the buffer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Direct3DObjectHandle CreateUploadBuffer(ulong size) => CreateBuffer(HeapUpload, size, StateGenericRead);

    /// <summary>Makes a BGRA texture in memory only the GPU uses.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="flags">The resource flags.</param>
    /// <param name="state">The state the texture starts in.</param>
    /// <returns>The ID3D12Resource, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">Direct3D 12 could not make the texture.</exception>
    public Direct3DObjectHandle CreateTexture(int width, int height, uint flags, uint state)
    {
        var heap = new HeapProperties(HeapDefault, 0, 0, 1, 1);
        var description = new ResourceDescription(DimensionTexture2D, 0, (ulong)width, (uint)height, 1, 1, DxgiFormats.Bgra, 1, 0, 0, flags);
        return CreateResource(in heap, in description, state, "make a texture");
    }

    /// <summary>Takes the HRESULT of showing a frame: a lost device is recorded, any other failure is an exception.</summary>
    /// <param name="result">What IDXGISwapChain::Present returned. Success codes such as DXGI_STATUS_OCCLUDED, which says the window is hidden, are not failures.</param>
    /// <exception cref="InvalidOperationException">DXGI could not show the frame and the device is not lost.</exception>
    public void Shown(int result) => _ = KeptDevice(result, "show the frame");

    /// <summary>Takes the HRESULT of a call that finds out the device is gone: a lost device is recorded, any other failure is an exception.</summary>
    /// <param name="result">What the call returned.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <returns><see langword="true"/> when the call worked, and <see langword="false"/> when the device is lost.</returns>
    /// <exception cref="InvalidOperationException">The call failed and the device is not lost.</exception>
    public bool KeptDevice(int result, string action)
    {
        if (HResult.IsDeviceLost(result))
        {
            // Every call on a removed device fails, so the work is dropped and the owner learns of it through IsLost.
            Volatile.Write(ref _lost, 1);
            return false;
        }

        HResult.Check(result, action);
        return true;
    }

    /// <summary>Makes a committed resource.</summary>
    /// <param name="heap">The heap properties.</param>
    /// <param name="description">The resource description.</param>
    /// <param name="state">The state the resource starts in.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <returns>The ID3D12Resource.</returns>
    private Direct3DObjectHandle CreateResource(in HeapProperties heap, in ResourceDescription description, uint state, string action)
    {
        var resourceId = Guids.Resource;
        HResult.Check(Device.CreateCommittedResource(in heap, 0, in description, state, 0, in resourceId, out var resource), action);
        return new(resource, ownsHandle: true);
    }

    /// <summary>Runs the closed command list on the queue.</summary>
    private void Execute()
    {
        var list = _list!.ToPointer();
        _queue!.Value.ExecuteCommandLists(1, in list);
    }

    /// <summary>Makes the device for one kind of adapter, with a swap chain when there is a window.</summary>
    /// <param name="window">The window handle, or 0.</param>
    /// <param name="software">True to use Windows' software rasteriser instead of the GPU.</param>
    /// <returns><see langword="true"/> when everything was made.</returns>
    private bool TryCreate(nint window, bool software)
    {
        try
        {
            CreateDevice(software);
            CreateQueueAndList();

            // A driver can make a device and still be unable to allocate, so one small texture proves the adapter works before the caller relies on it.
            CreateTexture(1, 1, AllowRenderTarget, StateRenderTarget).Dispose();
            if (window != 0)
            {
                CreateSwapChain(window);
            }

            Direct3D12KeptDevices.Keep(software, _device!.ToPointer());
            return true;
        }
        catch (InvalidOperationException ex)
        {
            // This adapter cannot do it, so the caller tries the next kind. The reason stays for the message if none works.
            _failure = ex.Message;
            ReleaseObjects();
            return false;
        }
    }

    /// <summary>Makes everything on the GPU, or on Windows' software rasteriser when the GPU cannot.</summary>
    /// <returns><see langword="true"/> when either adapter worked.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool TryEitherAdapter() => AdapterFallback.TryEither(this, static (device, software) => device.TryCreate(device._window, software));

    /// <summary>Makes the factory and the device.</summary>
    /// <param name="software">True to use Windows' software rasteriser.</param>
    /// <exception cref="InvalidOperationException">No device could be made.</exception>
    private void CreateDevice(bool software)
    {
        var factoryId = Guids.Factory;
        HResult.Check(NativeMethods.CreateFactory(0, in factoryId, out var factory), "make the DXGI factory");
        _factory = new(new(factory, ownsHandle: true));

        nint adapterPointer = 0;
        if (software)
        {
            var adapterId = Guids.Adapter;
            HResult.Check(_factory.Value.EnumWarpAdapter(in adapterId, out adapterPointer), "find the software adapter");
        }

        using var adapterOwner = new Direct3DObjectHandle(adapterPointer, ownsHandle: true);
        Direct3D12KeptDevices.DropRemoved(software);
        var deviceId = Guids.Device;
        HResult.Check(NativeMethods.CreateDevice(adapterOwner.ToPointer(), _featureLevel, in deviceId, out var device), "make the device");
        _device = new(new(device, ownsHandle: true));
    }

    /// <summary>Makes the queue, the allocator, the list, the fence and the render target view heap.</summary>
    /// <exception cref="InvalidOperationException">Direct3D 12 rejected one of the objects.</exception>
    private void CreateQueueAndList()
    {
        var queueDescription = new CommandQueueDescription(0, 0, 0, 0);
        var queueId = Guids.CommandQueue;
        HResult.Check(Device.CreateCommandQueue(in queueDescription, in queueId, out var queue), "make the command queue");
        _queue = new(new(queue, ownsHandle: true));

        var allocatorId = Guids.CommandAllocator;
        HResult.Check(Device.CreateCommandAllocator(0, in allocatorId, out var allocator), "make the command allocator");
        _allocator = new(new(allocator, ownsHandle: true));

        var listId = Guids.GraphicsCommandList;
        HResult.Check(Device.CreateCommandList(0, 0, allocator, 0, in listId, out var list), "make the command list");
        _list = new(new(list, ownsHandle: true));

        // A new list is open, and a frame starts by resetting it.
        HResult.Check(_list.Value.Close(), CloseAction);

        var fenceId = Guids.Fence;
        HResult.Check(Device.CreateFence(0, 0, in fenceId, out var fence), "make the fence");
        _fence = new(new(fence, ownsHandle: true));
        _fenceEvent = FenceEvent(NativeMethods.CreateEvent(0, 0, 0, 0));

        // One view for each frame buffer, and one for the layer.
        var heapDescription = new DescriptorHeapDescription(RenderTargetHeapType, BufferCount + 1, 0, 0);
        var heapId = Guids.DescriptorHeap;
        HResult.Check(Device.CreateDescriptorHeap(in heapDescription, in heapId, out var heap), "make the target heap");
        _targetHeap = new(new(heap, ownsHandle: true));
        _ = _targetHeap.Value.GetCPUDescriptorHandleForHeapStart(out _targetStart);
        _targetStride = Device.GetDescriptorHandleIncrementSize(RenderTargetHeapType);
    }

    /// <summary>Makes the flip model swap chain of the window.</summary>
    /// <param name="window">The window handle.</param>
    /// <exception cref="InvalidOperationException">The swap chain could not be made.</exception>
    private void CreateSwapChain(nint window)
    {
        var description = new SwapChainDescription1(0, 0, DxgiFormats.Bgra, 0, 1, 0, RenderTargetOutput, BufferCount, 0, FlipDiscard, 0, 0);
        HResult.Check(_factory!.Value.CreateSwapChainForHwnd(_queue!.ToPointer(), window, in description, 0, 0, out var first), "make the swap chain");
        using var firstOwner = new Direct3DObjectHandle(first, ownsHandle: true);
        var id = Guids.SwapChain;
        HResult.Check(Marshal.QueryInterface(first, in id, out var swapChain), "use the swap chain");
        _swapChain = new(new(swapChain, ownsHandle: true));
        _ = _factory.Value.MakeWindowAssociation(window, NoAltEnter);
    }

    /// <summary>Waits until the GPU has finished everything queued so far.</summary>
    /// <exception cref="InvalidOperationException">The GPU did not finish in time.</exception>
    private void WaitIdle()
    {
        var value = ++_fenceValue;
        WaitForFence(_queue!.Value.Signal(_fence!.ToPointer(), value), value);
    }

    /// <summary>Makes a render target view for each frame target there is.</summary>
    private void CreateTargetViews()
    {
        for (var i = 0; i < BufferCount && !_targets[i].IsInvalid; i++)
        {
            Device.CreateRenderTargetView(_targets[i].ToPointer(), 0, _targetStart + (nuint)(i * (int)_targetStride));
        }
    }

    /// <summary>Waits for the GPU while the device is being disposed, where a failure has nothing left to protect.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void TryWaitIdle() => _ = WaitOrGiveUp(this, static device => device.WaitIdle());

    /// <summary>Releases the frame targets and the texture and buffer behind them.</summary>
    private void ReleaseTargets()
    {
        for (var i = 0; i < _targets.Length; i++)
        {
            _targets[i].Dispose();
            _targets[i] = Direct3DObjectHandle.None;
        }

        _readBack?.Dispose();
        _readBack = null;
        _layer.Dispose();
        _layer = Direct3DObjectHandle.None;
    }

    /// <summary>Releases every Direct3D object the device holds.</summary>
    private void ReleaseObjects()
    {
        ReleaseTargets();
        _swapChain?.Dispose();
        _targetHeap?.Dispose();
        _fence?.Dispose();
        _list?.Dispose();
        _allocator?.Dispose();
        _queue?.Dispose();
        _device?.Dispose();
        _factory?.Dispose();
        if (_fenceEvent != 0)
        {
            _ = NativeMethods.CloseHandle(_fenceEvent);
        }

        _swapChain = null;
        _targetHeap = null;
        _fence = null;
        _list = null;
        _allocator = null;
        _queue = null;
        _device = null;
        _factory = null;
        _fenceEvent = 0;
        _fenceValue = 0;
    }
}
