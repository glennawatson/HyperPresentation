// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Windowing;

namespace HyperPresentation.Rendering.Direct3D;

/// <summary>
/// The Direct3D device, its context and where frames go: the swap chain of a window, or a texture that tests read back. The real
/// GPU is tried first and Windows' own software rasteriser second, so the backend starts on any machine. The device, context and
/// swap chain are generated COM interfaces; the textures and views the device owns are opaque COM pointers held as <see cref="nint"/>.
/// </summary>
[DebuggerDisplay("Direct3DDevice: {Width} x {Height}, window {HasWindow}")]
public sealed class Direct3DDevice : IDisposable
{
    /// <summary>The hardware driver type.</summary>
    private const uint HardwareDriver = 1;

    /// <summary>The driver type of WARP, the software rasteriser in Windows, which is the last driver type a device can be made for without an adapter.</summary>
    private const uint SoftwareDriver = 5;

    /// <summary>The creation flag that allows BGRA render targets.</summary>
    private const uint BgraSupport = 0x20;

    /// <summary>The SDK version every Direct3D 11 application passes.</summary>
    private const uint SdkVersion = 7;

    /// <summary>The window association flag that stops DXGI from switching to full screen on Alt+Enter, which the window's own full screen handles.</summary>
    private const uint NoAltEnter = 2;

    /// <summary>The DXGI usage of a buffer that is drawn into.</summary>
    private const uint RenderTargetOutput = 0x20;

    /// <summary>The swap effect that flips buffers, the fastest on Windows 10 and later.</summary>
    private const uint FlipDiscard = 4;

    /// <summary>The swap effect that copies buffers, which every Windows version has.</summary>
    private const uint Discard = 0;

    /// <summary>The buffers a flipping swap chain needs.</summary>
    private const uint FlipBuffers = 2;

    /// <summary>The usage of a texture the CPU reads back.</summary>
    private const uint UsageStaging = 3;

    /// <summary>The CPU access flag for reading.</summary>
    private const uint CpuRead = 0x20000;

    /// <summary>The map type for reading.</summary>
    private const uint MapRead = 1;

    /// <summary>The bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The frames a device without a window lets the GPU be behind before it waits.</summary>
    private const int FramesInFlight = 2;

    /// <summary>The HRESULT S_FALSE, which an event query answers while the GPU has not reached it.</summary>
    private const int QueryPending = 1;

    /// <summary>
    /// A DXGI factory that is never released, so that the graphics drivers stay loaded however often devices are made and dropped.
    /// Some drivers take a process-wide resource each time they are loaded and never give it back. Nothing is drawn with it, so a
    /// removed device or a changed adapter does not affect it.
    /// </summary>
    private static readonly Lazy<nint> DriverPin = new(static () =>
    {
        var factoryId = new Guid(0x770AAE78, 0xF26F, 0x4DBA, 0xA8, 0x29, 0x25, 0x3C, 0x83, 0xD1, 0xB3, 0x87);

        // A failed call leaves no factory, and then there is nothing to hold.
        _ = NativeMethods.CreateFactory(in factoryId, out var factory);
        return factory;
    });

    /// <summary>The event queries that tell when the GPU has run a frame, used in turn.</summary>
    private readonly Direct3DObjectHandle[] _frameQueries = [Direct3DObjectHandle.None, Direct3DObjectHandle.None];

    /// <summary>The frames handed to the GPU without a window.</summary>
    private ulong _framesQueued;

    /// <summary>One once DXGI reported that the device was removed or reset, after which nothing can be drawn with it.</summary>
    private int _lost;

    /// <summary>The ID3D11Device, or <see langword="null"/> before it is made and after it is disposed.</summary>
    private ID3D11Device? _device;

    /// <summary>The ID3D11DeviceContext, or <see langword="null"/> before it is made and after it is disposed.</summary>
    private ID3D11DeviceContext? _context;

    /// <summary>The IDXGISwapChain, or <see langword="null"/> when frames go to a texture.</summary>
    private IDXGISwapChain? _swapChain;

    /// <summary>The ID3D11Texture2D frames go to when there is no window.</summary>
    private Direct3DObjectHandle _frameTexture = Direct3DObjectHandle.None;

    /// <summary>The ID3D11Texture2D the CPU reads a frame back from.</summary>
    private Direct3DObjectHandle _readTexture = Direct3DObjectHandle.None;

    /// <summary>The ID3D11RenderTargetView of the current frame.</summary>
    private Direct3DObjectHandle _target = Direct3DObjectHandle.None;

    /// <summary>The ID3D11Texture2D a fading layer is drawn into, made the first time a frame of this size fades.</summary>
    private Direct3DObjectHandle _layerTexture = Direct3DObjectHandle.None;

    /// <summary>The ID3D11RenderTargetView of <see cref="_layerTexture"/>.</summary>
    private Direct3DObjectHandle _layerTarget = Direct3DObjectHandle.None;

    /// <summary>The ID3D11ShaderResourceView of <see cref="_layerTexture"/>.</summary>
    private Direct3DObjectHandle _layerView = Direct3DObjectHandle.None;

    /// <summary>Initializes a new instance of the <see cref="Direct3DDevice"/> class.</summary>
    /// <param name="window">The window handle, or 0 to draw into a texture.</param>
    /// <exception cref="InvalidOperationException">No Direct3D 11 device could be made.</exception>
    /// <exception cref="PlatformNotSupportedException">The process is not a 64 bit process.</exception>
    public Direct3DDevice(nint window)
    {
        // The interop structures hold pointers as 64 bit numbers.
        SixtyFourBitProcess.Require();
        _ = DriverPin.Value;
        if (!TryCreate(window, HardwareDriver) && !TryCreate(window, SoftwareDriver))
        {
            throw new InvalidOperationException("No Direct3D 11 device could be made.");
        }
    }

    /// <summary>Gets the device.</summary>
    /// <exception cref="ObjectDisposedException">The device is disposed.</exception>
    public ID3D11Device Device => _device ?? throw new ObjectDisposedException(nameof(Direct3DDevice));

    /// <summary>Gets the context that records the commands of a frame.</summary>
    /// <exception cref="ObjectDisposedException">The device is disposed.</exception>
    public ID3D11DeviceContext Context => _context ?? throw new ObjectDisposedException(nameof(Direct3DDevice));

    /// <summary>Gets the ID3D11RenderTargetView of the current frame, which is invalid while the frame has no size.</summary>
    public Direct3DObjectHandle Target => _target;

    /// <summary>Gets the ID3D11RenderTargetView a fading layer is drawn into, which is invalid before <see cref="EnsureLayer"/>.</summary>
    public Direct3DObjectHandle LayerTarget => _layerTarget;

    /// <summary>Gets the ID3D11ShaderResourceView a shader reads a fading layer through, which is invalid before <see cref="EnsureLayer"/>.</summary>
    public Direct3DObjectHandle LayerView => _layerView;

    /// <summary>Gets a value indicating whether frames go to a window.</summary>
    public bool HasWindow => _swapChain is not null;

    /// <summary>Gets a value indicating whether the device was removed or reset, so every later call on it fails and the backend has to be made again.</summary>
    public bool IsLost => Volatile.Read(ref _lost) != 0;

    /// <summary>Gets the frame width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Gets the frame height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>Gets the HRESULT DXGI answered when the swap chain's window was told to leave Alt+Enter alone, or 0 for a device without a window.</summary>
    public int AssociationResult { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        ReleaseTarget();
        for (var i = 0; i < _frameQueries.Length; i++)
        {
            _frameQueries[i].Dispose();
            _frameQueries[i] = Direct3DObjectHandle.None;
        }

        _framesQueued = 0;
        Direct3DComObjects.Release(_swapChain);
        Direct3DComObjects.Release(_context);
        Direct3DComObjects.Release(_device);
        _swapChain = null;
        _context = null;
        _device = null;
    }

    /// <summary>Makes the frame target again for a new size.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <exception cref="InvalidOperationException">Direct3D could not make the target.</exception>
    public void Resize(int width, int height)
    {
        ReleaseTarget();
        Width = width;
        Height = height;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        if (_swapChain is { } swapChain)
        {
            BindWindowBuffer(swapChain.ResizeBuffers(0, (uint)width, (uint)height, 0, 0));
            return;
        }

        _frameTexture = CreateTexture(new((uint)width, (uint)height, 1, 1, DxgiFormats.Bgra, 1, 0, 0, BindFlags.RenderTarget | BindFlags.ShaderResource, 0, 0));
        _readTexture = CreateTexture(new((uint)width, (uint)height, 1, 1, DxgiFormats.Bgra, 1, 0, UsageStaging, 0, CpuRead, 0));
        _target = CreateView(_frameTexture, "make the frame target");
    }

    /// <summary>Makes the window's buffer the frame target after a resize, or records that the device was removed.</summary>
    /// <param name="resized">What resizing the window's buffers returned.</param>
    /// <exception cref="InvalidOperationException">Direct3D could not make the target.</exception>
    /// <remarks>Resizes come from the window procedure, so a removed device is recorded rather than thrown out of it.</remarks>
    public void BindWindowBuffer(int resized)
    {
        if (!KeptDevice(resized, "resize the window buffers") || _swapChain is not { } swapChain)
        {
            return;
        }

        // IID_ID3D11Texture2D, 6f15aaf2-d208-4e89-9ab4-489535d34f9c.
        var texture2D = new Guid(0x6F15AAF2, 0xD208, 0x4E89, 0x9A, 0xB4, 0x48, 0x95, 0x35, 0xD3, 0x4F, 0x9C);
        HResult.Check(swapChain.GetBuffer(0, in texture2D, out var backBuffer), "get the window buffer");
        using var buffer = new Direct3DObjectHandle(backBuffer, ownsHandle: true);
        _target = CreateView(buffer, "make the window target");
    }

    /// <summary>Makes the texture a fading layer is drawn into, the size of the frame, unless this size already has one.</summary>
    /// <exception cref="InvalidOperationException">Direct3D could not make the layer.</exception>
    public void EnsureLayer()
    {
        if (!_layerView.IsInvalid)
        {
            return;
        }

        _layerTexture = CreateTexture(new((uint)Width, (uint)Height, 1, 1, DxgiFormats.Bgra, 1, 0, 0, BindFlags.RenderTarget | BindFlags.ShaderResource, 0, 0));
        _layerTarget = CreateView(_layerTexture, "make the layer target");
        HResult.Check(Device.CreateShaderResourceView(_layerTexture.ToPointer(), 0, out var view), "make the layer view");
        _layerView = new(view, ownsHandle: true);
    }

    /// <summary>
    /// Shows the frame in the window and waits for the display's refresh. Without a window it hands the frame to the GPU and, when
    /// the GPU is more than two frames behind, waits for it to catch up.
    /// </summary>
    /// <exception cref="InvalidOperationException">Direct3D could not make or read the query that tracks a frame, or could not show the frame.</exception>
    public void Present()
    {
        if (_swapChain is { } swapChain)
        {
            Shown(swapChain.Present(1, 0));
            return;
        }

        // Presenting hands a frame's commands to the GPU and its swap chain limits how far ahead the CPU runs. With no window nothing does
        // either, so the frames are flushed and followed by an event query, and a frame waits for the one two frames before it. Without that
        // wait a fast CPU queues frames without end, and layers that keep every discarded dynamic buffer until the GPU has run the frame
        // that used it, such as DXVK, run out of memory.
        var slot = (int)(_framesQueued % FramesInFlight);
        var query = _frameQueries[slot];
        var context = Context;
        if (query.IsInvalid)
        {
            HResult.Check(Device.CreateQuery(new(0, 0), out var made), "make a frame query");
            query = new(made, ownsHandle: true);
            _frameQueries[slot] = query;
        }
        else
        {
            var wait = default(SpinWait);
            int state;
            while ((state = context.GetData(query.ToPointer(), out _, sizeof(uint), 0)) == QueryPending)
            {
                // The default threshold lets the wait give up its time slice, so a slow GPU does not keep a whole core busy.
                wait.SpinOnce();
            }

            HResult.Check(state, "read a frame query");
        }

        context.End(query.ToPointer());
        _framesQueued++;
        context.Flush();
    }

    /// <summary>Reads the frame texture as BGRA with the top line first. Only frames drawn without a window can be read.</summary>
    /// <param name="destination">Receives width * height * 4 bytes.</param>
    /// <exception cref="InvalidOperationException">The frame goes to a window, Direct3D could not map it, or Direct3D gave no address for it.</exception>
    public void ReadPixels(Span<byte> destination)
    {
        if (_frameTexture.IsInvalid || _readTexture.IsInvalid)
        {
            throw new InvalidOperationException("Only a frame drawn without a window can be read back.");
        }

        var context = Context;
        var readTexture = _readTexture.ToPointer();
        context.CopyResource(readTexture, _frameTexture.ToPointer());
        HResult.Check(context.Map(readTexture, 0, MapRead, 0, out var mapped), "read the frame");
        try
        {
            var rowBytes = Width * BytesPerPixel;
            var rows = MappedMemory.AsSpan(mapped.Data, ((Height - 1) * (int)mapped.RowPitch) + rowBytes, "read the frame");
            for (var row = 0; row < Height; row++)
            {
                rows.Slice(row * (int)mapped.RowPitch, rowBytes).CopyTo(destination.Slice(row * rowBytes, rowBytes));
            }
        }
        finally
        {
            context.Unmap(readTexture, 0);
        }
    }

    /// <summary>Makes the device for one driver type, with a swap chain when there is a window. A device is made once.</summary>
    /// <param name="window">The window handle, or 0.</param>
    /// <param name="driver">The driver type.</param>
    /// <returns><see langword="true"/> when the device was made.</returns>
    /// <exception cref="InvalidOperationException">The device was made already.</exception>
    public bool TryCreate(nint window, uint driver)
    {
        // With no adapter given, Windows takes only the driver types hardware to WARP and answers E_INVALIDARG to any other, but
        // layers such as DXVK ignore the driver type, so the value is checked here instead of left to the driver.
        if (driver is < HardwareDriver or > SoftwareDriver)
        {
            return false;
        }

        // A second device would replace the first one's objects without releasing them.
        if (_device is not null)
        {
            throw new InvalidOperationException("The Direct3D device was already made.");
        }

        // Windows' DXGI refuses a handle that is no window, but layers such as DXVK make a swap chain for it.
        if (window != 0 && !Win32WindowHandle.Exists(window))
        {
            return false;
        }

        if (window == 0)
        {
            if (NativeMethods.CreateDevice(0, driver, 0, BgraSupport, 0, 0, SdkVersion, out var device, 0, out var context) < 0)
            {
                return false;
            }

            Direct3DComObjects.Take(device, out ID3D11Device madeDevice);
            Direct3DComObjects.Take(context, out ID3D11DeviceContext madeContext);
            _device = madeDevice;
            _context = madeContext;
            return true;
        }

        return TryCreateWithSwapChain(window, driver, FlipDiscard, FlipBuffers) || TryCreateWithSwapChain(window, driver, Discard, 1);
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

    /// <summary>Reads the window DXGI watches for Alt+Enter, which is the window the swap chain was made for once <see cref="NoAltEnter"/> is set.</summary>
    /// <returns>The window handle, or 0 for a device without a window.</returns>
    /// <exception cref="InvalidOperationException">DXGI could not answer.</exception>
    public nint WindowAssociation()
    {
        if (_swapChain is not { } swapChain)
        {
            return 0;
        }

        HResult.Check(SwapChainFactory.GetWindowAssociation(swapChain, out var window), "read the window association");
        return window;
    }

    /// <summary>Asks DXGI to switch the swap chain to or from full screen, as Alt+Enter does when DXGI is left to handle it.</summary>
    /// <param name="fullscreen"><see langword="true"/> to enter full screen.</param>
    /// <returns>The HRESULT, which is negative when the switch is not possible, such as for a window with no output, and always negative for a device without a window.</returns>
    public int SetFullscreen(bool fullscreen) =>
        _swapChain is { } swapChain ? swapChain.SetFullscreenState(fullscreen ? 1 : 0, 0) : -1;

    /// <summary>Reads whether DXGI has the swap chain in full screen.</summary>
    /// <returns><see langword="true"/> when it is full screen; always <see langword="false"/> for a device without a window.</returns>
    /// <exception cref="InvalidOperationException">DXGI could not answer.</exception>
    public bool IsFullscreen()
    {
        if (_swapChain is not { } swapChain)
        {
            return false;
        }

        HResult.Check(swapChain.GetFullscreenState(out var fullscreen, 0), "read the full screen state");
        return fullscreen != 0;
    }

    /// <summary>Makes a BGRA texture.</summary>
    /// <param name="description">The texture description.</param>
    /// <returns>The ID3D11Texture2D, which the caller disposes.</returns>
    /// <exception cref="InvalidOperationException">Direct3D could not make the texture.</exception>
    public Direct3DObjectHandle CreateTexture(in Texture2DDescription description)
    {
        HResult.Check(Device.CreateTexture2D(in description, 0, out var texture), "make a texture");
        return new(texture, ownsHandle: true);
    }

    /// <summary>Makes the device and the swap chain of a window.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="driver">The driver type.</param>
    /// <param name="swapEffect">How buffers are swapped.</param>
    /// <param name="buffers">The number of buffers.</param>
    /// <returns><see langword="true"/> when both were made.</returns>
    private bool TryCreateWithSwapChain(nint window, uint driver, uint swapEffect, uint buffers)
    {
        var description = new SwapChainDescription(0, 0, 0, 0, DxgiFormats.Bgra, 0, 0, 1, 0, RenderTargetOutput, buffers, (ulong)window, 1, swapEffect, 0);
        if (NativeMethods.CreateDeviceAndSwapChain(0, driver, 0, BgraSupport, 0, 0, SdkVersion, in description, out var swapChain, out var device, 0, out var context) < 0)
        {
            return false;
        }

        Direct3DComObjects.Take(swapChain, out IDXGISwapChain madeSwapChain);
        Direct3DComObjects.Take(device, out ID3D11Device madeDevice);
        Direct3DComObjects.Take(context, out ID3D11DeviceContext madeContext);
        _swapChain = madeSwapChain;
        _device = madeDevice;
        _context = madeContext;

        // DXGI otherwise watches the window's messages for Alt+Enter and switches the swap chain to full screen behind the window's back.
        // The association is a courtesy: a swap chain that cannot be associated still works, so a failure is kept for a caller to read.
        AssociationResult = SwapChainFactory.MakeWindowAssociation(madeSwapChain, window, NoAltEnter);
        return true;
    }

    /// <summary>Makes a render target view of a texture.</summary>
    /// <param name="texture">The texture.</param>
    /// <param name="action">What was being done, for the message.</param>
    /// <returns>The ID3D11RenderTargetView.</returns>
    /// <exception cref="InvalidOperationException">Direct3D could not make the view.</exception>
    private Direct3DObjectHandle CreateView(Direct3DObjectHandle texture, string action)
    {
        HResult.Check(Device.CreateRenderTargetView(texture.ToPointer(), 0, out var view), action);
        return new(view, ownsHandle: true);
    }

    /// <summary>Releases the frame target and the textures behind it.</summary>
    private void ReleaseTarget()
    {
        if (_context is { } context)
        {
            // A swap chain cannot resize its buffers while the context still draws into one.
            nint none = 0;
            context.OMSetRenderTargets(1, in none, 0);
        }

        _target.Dispose();
        _frameTexture.Dispose();
        _readTexture.Dispose();
        _layerView.Dispose();
        _layerTarget.Dispose();
        _layerTexture.Dispose();
        _target = Direct3DObjectHandle.None;
        _frameTexture = Direct3DObjectHandle.None;
        _readTexture = Direct3DObjectHandle.None;
        _layerView = Direct3DObjectHandle.None;
        _layerTarget = Direct3DObjectHandle.None;
        _layerTexture = Direct3DObjectHandle.None;
    }
}
