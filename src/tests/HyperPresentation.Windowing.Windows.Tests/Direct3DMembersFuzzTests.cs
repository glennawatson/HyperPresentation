// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Calls the Direct3D 11 types directly with generated sizes and colours and reads back what they draw. Skips off Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DMembersFuzzTests
{
    /// <summary>The largest side of a frame or tile.</summary>
    private const int MostSide = 16;

    /// <summary>The alpha of an opaque colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The DXGI result for a removed device.</summary>
    private const uint DeviceRemoved = 0x887A0005;

    /// <summary>The DXGI usage of a buffer that is drawn into.</summary>
    private const uint BufferUsage = 0x20;

    /// <summary>The device flag for BGRA surfaces.</summary>
    private const uint BgraSupport = 0x20;

    /// <summary>The Direct3D 11 SDK version.</summary>
    private const uint SdkVersion = 7;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>Verifies that a frame drawn through the concrete frame pass, clip and tile included, reads back as its colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColourAndSize_IsReadBackThroughTheConcretePass()
    {
        using var backend = new Direct3DRenderBackend();
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.UInt, Gen.Bool).Sample(
            (width, height, color, smooth) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                backend.Resize(new(width, height));
                return DrawsAndReads(backend, color | Opaque, smooth);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a tile made by the factory keeps the pixels written into it, once dirty and until disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTile_KeepsWhatIsWritten()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Byte).Sample(
            (width, height, value) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var retired = new ConcurrentQueue<Direct3DRetired>();
                var tile = (Direct3DTileSurface)new Direct3DSurfaceFactory(retired).Create(width, height);
                return HoldsPixels(tile, width, height, value);
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a windowless device follows every size, has a target only when there is one, and records a lost device.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySize_IsFollowedByTheDevice()
    {
        using var device = new Direct3DDevice(0);
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide]).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                device.Resize(width, height);
                device.Present();
                var sized = width > 0 && height > 0;
                return FieldValues.All(
                    device.Width == width,
                    device.Height == height,
                    device.Target.IsInvalid != sized,
                    device.AssociationResult == 0,
                    !device.IsLost,
                    !sized || LayerAndPixels(device, width, height));
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
        device.Shown(unchecked((int)DeviceRemoved));

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
        await Assert.That(device.IsLost).IsTrue();
    }

    /// <summary>Verifies that a failure names its action and result, and that the retired pair keeps each handle in its place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyResult_IsNamedInTheFailure()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.String[Gen.Char['a', 'z'], 0, MostSide]).Sample(
            (result, action) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var message = HResult.Failure(result, action).Message;
                using var texture = new Direct3DObjectHandle(0, ownsHandle: false);
                using var view = new Direct3DObjectHandle(0, ownsHandle: false);
                var retired = new Direct3DRetired(texture, view);
                return FieldValues.All(
                    message.Contains(action, StringComparison.Ordinal),
                    message.Contains(result.ToString("X8", System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal),
                    ReferenceEquals(retired.Texture, texture),
                    ReferenceEquals(retired.View, view),
                    texture.ToPointer() == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a swap chain keeps the window it is associated with.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySwapChain_ReportsTheWindowItWasAssociatedWith()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test("This needs a Windows desktop for a swap chain to present to.");
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        using var device = new Direct3DDevice(0);
        var swapChain = MakeSwapChain(handle);
        var checkedCases = 0;
        Gen.UInt[0, PixelBytes].Sample(
            flags =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var made = SwapChainFactory.MakeWindowAssociation(swapChain, handle, flags);
                var read = SwapChainFactory.GetWindowAssociation(swapChain, out var associated);
                return made >= 0 && read >= 0 && (associated == handle || associated == 0);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);
        Direct3DComObjects.Release(swapChain);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Makes a swap chain for a window the way the device does.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The swap chain.</returns>
    /// <exception cref="InvalidOperationException">Direct3D made no swap chain.</exception>
    private static IDXGISwapChain MakeSwapChain(nint window)
    {
        var description = new SwapChainDescription(0, 0, 0, 0, DxgiFormats.Bgra, 0, 0, 1, 0, BufferUsage, 1, (ulong)window, 1, 0, 0);
        HResult.Check(
            HyperPresentation.Rendering.Direct3D.Interop.NativeMethods.CreateDeviceAndSwapChain(
                0,
                1,
                0,
                BgraSupport,
                0,
                0,
                SdkVersion,
                in description,
                out var swapChain,
                out var device,
                0,
                out var context),
            "make a swap chain");
        Direct3DComObjects.Take(swapChain, out IDXGISwapChain made);
        _ = Marshal.Release(device);
        _ = Marshal.Release(context);
        return made;
    }

    /// <summary>Draws one colour over the frame through a pass made directly, and reads it back.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="color">The opaque colour.</param>
    /// <param name="smooth">Whether the tile is drawn smoothed.</param>
    /// <returns>Whether the frame's first pixel is the colour and the backend reports its parts.</returns>
    private static bool DrawsAndReads(Direct3DRenderBackend backend, uint color, bool smooth)
    {
        var size = backend.Size;
        using var tile = backend.Surfaces.Create(1, 1);
        _ = tile.Write(color, static (target, in value) => Fill(target.Pixels, value));
        using (backend.BeginFrame())
        {
            var pass = new QuadFramePass<Direct3DTileSurface>(backend);
            var all = new HyperPresentation.Core.Layout.LayoutRect(0, 0, size.Width, size.Height);
            pass.Clear(Opaque);
            pass.SetClip(all);
            pass.FillRect(all, color);
            pass.DrawSurface(tile, all, smooth);
            pass.ClearClip();
            pass.SetOpacity(1);
            pass.Dispose();
        }

        backend.Present();
        var pixels = new byte[size.Width * size.Height * PixelBytes];
        backend.ReadPixels(pixels);
        return MemoryMarshal.Read<uint>(pixels) == color && !backend.Quads.Batches.IsEmpty && backend.Device.Width == size.Width;
    }

    /// <summary>Fills pixels with one colour.</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="color">The colour.</param>
    /// <returns>True, as the pixels changed.</returns>
    private static bool Fill(Span<byte> pixels, uint color)
    {
        MemoryMarshal.Cast<byte, uint>(pixels).Fill(color);
        return true;
    }

    /// <summary>Writes a tile and reads it back through a lease.</summary>
    /// <param name="tile">The tile.</param>
    /// <param name="width">The width it was made with.</param>
    /// <param name="height">The height it was made with.</param>
    /// <param name="value">The byte written.</param>
    /// <returns>Whether every answer matched.</returns>
    private static bool HoldsPixels(Direct3DTileSurface tile, int width, int height, byte value)
    {
        var shaped = tile.Width == width && tile.Height == height && tile.ByteSize == width * height * PixelBytes && tile.Stride >= width * PixelBytes;
        _ = tile.Write(value, static (target, in written) =>
        {
            target.Pixels.Fill(written);
            return true;
        });
        var dirty = tile.TakeDirty() && !tile.TakeDirty();
        var leased = tile.TryLease(out var pixels) && pixels[0] == value;
        tile.EndLease();
        tile.Dispose();
        return shaped && dirty && leased && tile.IsDisposed && !tile.TryLease(out _);
    }

    /// <summary>Makes the layer and a texture of a sized device, and reads its frame.</summary>
    /// <param name="device">The device.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>Whether each was made.</returns>
    private static bool LayerAndPixels(Direct3DDevice device, int width, int height)
    {
        device.EnsureLayer();
        using var texture = device.CreateTexture(new((uint)width, (uint)height, 1, 1, DxgiFormats.Bgra, 1, 0, 0, BindFlags.ShaderResource, 0, 0));
        var pixels = new byte[width * height * PixelBytes];
        device.ReadPixels(pixels);
        return FieldValues.All(!device.LayerTarget.IsInvalid, !device.LayerView.IsInvalid, !texture.IsInvalid);
    }
}
