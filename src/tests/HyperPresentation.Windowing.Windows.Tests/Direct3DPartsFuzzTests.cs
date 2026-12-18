// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Rendering.Direct3D12.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Drives the parts the Direct3D backends are built from: devices and pipelines after they are closed, upload buffers of any size,
/// swap chains that fail, and any calls on a frame pass. Skips off Windows. The COM interfaces (ID3D11, ID3D12, ID3DBlob and IDXGI)
/// have no fuzz test of their own: their placeholder slots cannot be called, and the rest is reached through the real objects.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DPartsFuzzTests
{
    /// <summary>The last driver type Windows takes.</summary>
    private const int MostDriver = 5;

    /// <summary>The largest side of a frame.</summary>
    private const int MostSide = 32;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The most calls on a pass.</summary>
    private const int MostCalls = 12;

    /// <summary>The state of a texture the pixel shader reads.</summary>
    private const uint PixelResourceState = 0x80;

    /// <summary>The DXGI result for a removed device.</summary>
    private const uint DeviceRemoved = 0x887A0005;

    /// <summary>The most vertices in a frame.</summary>
    private const int MostVertices = 6000;

    /// <summary>The largest upload asked for.</summary>
    private const int MostBytes = 1 << 19;

    /// <summary>The alignment of an upload.</summary>
    private const int Placement = 512;

    /// <summary>Verifies that a closed Direct3D 11 device refuses its objects, has no window and can be closed again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyClosedDirect3D11Device_RefusesItsObjects()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, 3], Gen.UInt[0, 8], Gen.Bool).Sample(
            (times, driver, fullscreen) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var device = new Direct3DDevice(0);
                var windowless = device.Device is ID3D11Device && device.Context is ID3D11DeviceContext && !device.HasWindow && !device.IsFullscreen()
                    && device.SetFullscreen(fullscreen) < 0 && device.WindowAssociation() == 0;
                for (var i = 0; i < times; i++)
                {
                    device.Dispose();
                }

                var refused = Refuses<ObjectDisposedException>(() => _ = device.Device) && Refuses<ObjectDisposedException>(() => _ = device.Context);
                var made = device.TryCreate(0, driver);
                device.Dispose();
                return windowless && refused && (!made || driver is > 0 and <= MostDriver);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a search for a swap chain's factory that failed is the answer, and nothing is taken or read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFailedFactorySearch_IsTheAnswer()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[int.MinValue, -1], Gen.UInt, Gen.Int).Sample(
            (result, flags, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                nint window = handle;
                return SwapChainFactory.Take(result, window) is null
                    && SwapChainFactory.Associate(result, null, window, flags) == result
                    && SwapChainFactory.Read(result, null, ref window) == result
                    && window == handle;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that an upload buffer holds at least what is asked and nothing once closed, and copies are aligned.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUploadSize_IsHeldUntilClosed()
    {
        using var device = new Direct3D12Device(0);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostBytes], Gen.Int[1, MostBytes], Gen.Int[1, MostSide], Gen.Int[1, MostSide]).Sample(
            (first, second, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var upload = new Direct3D12UploadBuffer(device);
                var empty = upload.Mapped.IsEmpty && upload.Resource.IsInvalid && Refuses<InvalidOperationException>(() => _ = upload.GpuAddress);
                upload.Ensure(first);
                upload.Ensure(second);
                var held = upload.Capacity >= Math.Max(first, second) && upload.Mapped.Length == upload.Capacity && upload.GpuAddress != 0;
                var size = Direct3D12Textures.UploadSize(width, height);
                var copy = new Direct3D12TextureCopy(upload.Resource, width, height, width * BytesPerPixel, true);
                upload.Dispose();
                return empty && held && upload.Capacity == 0 && size % Placement == 0 && size >= copy.Stride * copy.Height;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a Direct3D 12 device and pipeline can be closed any number of times, and then refuse their objects.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberOfDisposals_CloseADirect3D12DeviceOnce()
    {
        var checkedCases = 0;
        Gen.Int[2, 4].Sample(
            times =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var device = new Direct3D12Device(0);
                var pipeline = Direct3D12Pipeline.Create(device);
                var made = device.Device is ID3D12Device && device.List is ID3D12GraphicsCommandList && pipeline.WhitePending && !pipeline.White.IsInvalid;
                pipeline.WhiteWritten();
                made &= !pipeline.WhitePending;
                for (var i = 0; i < times; i++)
                {
                    pipeline.Dispose();
                    device.Dispose();
                }

                return made && Refuses<ObjectDisposedException>(() => _ = device.Device) && Refuses<ObjectDisposedException>(() => _ = device.List);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that error text is read from any blob without its padding, and no blob gives no text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBlobText_LosesOnlyItsPadding()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String.AlphaNumeric, Gen.Int[0, 3]).Sample(
            (text, padding) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bytes = Encoding.UTF8.GetBytes(text + new string('\0', padding));
                return BlobText.Of(bytes) == text && BlobText.Read(null).Length == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any calls on either backend's frame pass leave a frame whose last clear decides every pixel.</summary>
    /// <param name="newer">Whether to draw with Direct3D 12.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AnyPassCalls_EndWithTheLastClear(bool newer)
    {
        var checkedCases = 0;
        var older = newer ? null : new Direct3DRenderBackend();
        var latest = newer ? new Direct3D12RenderBackend() : null;
        using var backend = (IRenderBackend?)older ?? latest!;
        PixelReader reader = older is not null ? older.ReadPixels : latest!.ReadPixels;
        Gen.Select(Gen.UInt.Array[0, MostCalls], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte).Sample(
            (calls, width, height, blue) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return DrawsThenClears(backend, reader, calls, new(width, height), blue);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a resource wrapped in an interface can be closed any number of times, and mapped memory is read as is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResourceAndMapping_AreHandledOnce()
    {
        using var device = new Direct3D12Device(0);
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[1, 3], Gen.Byte.Array[0, MostSide]).Sample(
            (width, height, times, bytes) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var texture = device.CreateTexture(width, height, 0, PixelResourceState);
                var resource = new Direct3DInterface<ID3D12Resource>(texture);
                var wrapped = resource.ToPointer() != 0 && resource.Value is ID3D12Resource;
                for (var i = 0; i < times; i++)
                {
                    resource.Dispose();
                }

                Direct3DComObjects.Release(null);
                Direct3DComObjects.Release(bytes);
                var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                var read = MappedMemory.AsSpan((ulong)pinned.AddrOfPinnedObject(), bytes.Length, "read").SequenceEqual(bytes) || bytes.Length == 0;
                pinned.Free();
                return wrapped && texture.IsClosed && read && Refuses<InvalidOperationException>(() => _ = MappedMemory.AsSpan(0, width, "read").Length);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a device on a window starts out of full screen, can be told to stay out, and can be made again or refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowedDirect3D11Device_StaysOutOfFullScreen()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test("This needs a Windows desktop for a swap chain to present to.");
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        var checkedCases = 0;
        Gen.UInt[1, MostDriver].Sample(
            driver =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var device = new Direct3DDevice(handle);
                var windowed = device.HasWindow && !device.IsFullscreen() && device.SetFullscreen(false) >= 0;
                device.Dispose();
                var made = device.TryCreate(handle, driver);
                var consistent = made == device.HasWindow;
                device.Dispose();
                return windowed && consistent;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a <see cref="Direct3DPipeline"/> takes any number of vertices, growing as needed, and can be closed again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVertexCount_IsTakenByThePipeline()
    {
        using var device = new Direct3DDevice(0);
        var pipeline = Direct3DPipeline.Create(device);
        var checkedCases = 0;
        Gen.Int[0, MostVertices].Sample(
            count =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                pipeline.BeginFrame(new QuadVertex[count]);
                return !pipeline.WhiteView.IsInvalid && !pipeline.Nearest.IsInvalid && !pipeline.Linear.IsInvalid;
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        pipeline.Dispose();
        pipeline.Dispose();

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that showing a frame records a lost device, refuses any other failure and takes every success.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShowResult_IsTakenByTheDirect3D12Device()
    {
        using var device = new Direct3D12Device(0);
        var checkedCases = 0;
        Gen.Int.Sample(
            result =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var lost = HyperPresentation.Rendering.Direct3D12.Interop.HResult.IsDeviceLost(result);
                var refused = Refuses<InvalidOperationException>(() => device.Shown(result));
                return refused == (!lost && result < 0) && (!lost || device.IsLost);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);
        device.Shown(unchecked((int)DeviceRemoved));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(device.IsLost).IsTrue();
    }

    /// <summary>Verifies that a blob's bytes and a missing handle are read the same whether or not there is anything to read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBlobBytesAndHandle_AreReadOrReplaced()
    {
        var checkedCases = 0;
        Gen.Byte.Array[0, MostSide].Sample(
            bytes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pinned = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                var text = BlobText.ReadAt(pinned.AddrOfPinnedObject(), bytes.Length);
                pinned.Free();
                using var handle = new Direct3DObjectHandle(0, ownsHandle: false);
                return text == BlobText.Of(bytes)
                    && ReferenceEquals(Direct3DObjectHandle.OrNone(handle), handle)
                    && ReferenceEquals(Direct3DObjectHandle.OrNone(null), Direct3DObjectHandle.None);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Draws the calls, clears, and reads the frame.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="reader">Reads the backend's frame.</param>
    /// <param name="calls">A number for each call.</param>
    /// <param name="size">The frame's size.</param>
    /// <param name="blue">The blue of the clear.</param>
    /// <returns>Whether every pixel checked is the clear colour and foreign surfaces are refused.</returns>
    private static bool DrawsThenClears(IRenderBackend backend, PixelReader reader, uint[] calls, SurfaceSize size, byte blue)
    {
        backend.Resize(size);
        using var tile = backend.Surfaces.Create(1, 1);
        bool refused;
        using (var pass = backend.BeginFrame())
        {
            foreach (var call in calls)
            {
                GeneratedPassCalls.Make(pass, tile, call);
            }

            refused = GeneratedPassCalls.RefusesForeignSurface(pass)
                && pass.Size == size && pass is QuadFramePass<Direct3DTileSurface> or QuadFramePass<Direct3D12TileSurface>;
            pass.SetOpacity(1);
            pass.ClearClip();
            pass.Clear(0xFF000000U | blue);
        }

        var pixels = new byte[size.Width * size.Height * BytesPerPixel];
        reader(pixels);
        return refused && pixels[0] == blue && pixels[^BytesPerPixel] == blue && pixels[^1] == byte.MaxValue
            && backend.Surfaces is Direct3DSurfaceFactory or Direct3D12SurfaceFactory;
    }

    /// <summary>Tells whether a call is refused with an exception.</summary>
    /// <typeparam name="TException">The refusal.</typeparam>
    /// <param name="call">The call.</param>
    /// <returns>Whether it was refused.</returns>
    private static bool Refuses<TException>(Action call)
        where TException : Exception
    {
        try
        {
            call();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }
}
