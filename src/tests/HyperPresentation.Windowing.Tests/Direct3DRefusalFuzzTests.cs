// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Gives the Direct3D backends, devices and the Windows backend choice generated calls that they take or refuse: windows that
/// do not exist, pictures of another backend, many draws in one frame and calls after disposal. Skips off Windows.
/// </summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Direct3DRefusalFuzzTests
{
    /// <summary>Why a test skips off Windows.</summary>
    private const string WindowsOnly = "Direct3D only runs on Windows.";

    /// <summary>The frame side.</summary>
    private const int Side = 32;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The fewest rectangles of a frame with more vertices than the buffers start with.</summary>
    private const int ManyDraws = 1100;

    /// <summary>The most.</summary>
    private const int MostDraws = 1400;

    /// <summary>The frames with many draws.</summary>
    private const int ManyRuns = 4;

    /// <summary>The window handles tried.</summary>
    private const int Windows = 40;

    /// <summary>A window handle no window has.</summary>
    private const int NoSuchWindow = 0x0BAD;

    /// <summary>The first driver kind Direct3D does not have.</summary>
    private const int UnknownDriver = 6;

    /// <summary>A window that does not exist gets no Direct3D device, and the choice answers with what it can.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWindowThatIsNotThere_GetsNoDevice()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var real = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var shown = Win32DialogDriver.CanShowDialogs ? (nint)real.WindowHandle : 0;
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, NoSuchWindow], Gen.Int[0, (int)RenderBackendPreference.Vulkan], Gen.Int[UnknownDriver, int.MaxValue], Gen.Bool).Sample(
            (window, preference, driver, existing) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var handle = existing && shown != 0 ? shown : -(nint)window;
                using var chosen = Win32GpuBackends.Start((RenderBackendPreference)preference, handle);
                using var device = new Direct3DDevice(0);
                using var newer = new Direct3D12Device(0);
                return !device.HasWindow
                    && !newer.HasWindow
                    && !device.TryCreate(0, (uint)driver)
                    && (handle == shown ? chosen is not null : chosen is null
                        && Refused(() => new Direct3DDevice(handle).Dispose())
                        && Refused(() => new Direct3D12Device(handle).Dispose()));
            },
            iter: Windows,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(Windows);
    }

    /// <summary>Any call on a backend answers as documented, before and after disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCall_IsAnsweredOrRefused()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Int[1, Side], Gen.Int[1, Side], Gen.Int).Sample(
            (newer, width, height, result) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                IRenderBackend backend = newer ? new Direct3D12RenderBackend() : new Direct3DRenderBackend();
                return Calls(backend, width, height) && Checks(result);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Frames with more draws and pictures than the buffers start with draw as the CPU backend draws them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyManyDraws_GrowTheBuffers()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[ManyDraws, MostDraws], Gen.UInt).Sample(
            (count, color) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var presented = Array.Empty<byte>();
                using var cpu = new CpuRenderBackend((pixels, _, _) => presented = pixels.ToArray());
                var older = new byte[Side * Side * PixelBytes];
                using (var gpu = new Direct3DRenderBackend())
                {
                    Many(gpu, count, color);
                    gpu.ReadPixels(older);
                }

                var newer = new byte[Side * Side * PixelBytes];
                using (var gpu = new Direct3D12RenderBackend())
                {
                    Many(gpu, count, color);
                    gpu.ReadPixels(newer);
                }

                Many(cpu, count, color);
                return BackendParityFrame.MaxDifference(presented, older) <= BackendParityFrame.Tolerance
                    && BackendParityFrame.MaxDifference(presented, newer) <= BackendParityFrame.Tolerance;
            },
            iter: ManyRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(ManyRuns);
    }

    /// <summary>Draws one frame of many one-pixel pictures and rectangles.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="count">How many of each.</param>
    /// <param name="color">The colour of the rectangles.</param>
    private static void Many(IRenderBackend backend, int count, uint color)
    {
        backend.Resize(new(Side, Side));
        var pictures = new IRenderSurface[count];
        for (var i = 0; i < count; i++)
        {
            pictures[i] = backend.Surfaces.Create(1, 1);
            _ = pictures[i].Write(
                i,
                static (target, in shade) =>
                {
                    target.Pixels.Fill((byte)shade);
                    target.Pixels[PixelBytes - 1] = byte.MaxValue;
                    return true;
                });
        }

        using (var pass = backend.BeginFrame())
        {
            pass.Clear(color | 0xFF000000);

            // A clip that covers the frame, then none, gives the draws before and after the same result.
            pass.SetClip(new(0, 0, Side, Side));
            pass.FillRect(new(0, 0, 1, 1), color);
            pass.ClearClip();
            for (var i = 0; i < count; i++)
            {
                var x = i % Side;
                var y = i / Side % Side;
                pass.FillRect(new(Side - 1 - x, y, 1, 1), color);
                pass.DrawSurface(pictures[i], new(x, y, 1, 1), false);
            }
        }

        foreach (var picture in pictures)
        {
            picture.Dispose();
        }
    }

    /// <summary>Makes the calls on a backend that answer the same whatever is drawn, then disposes it twice.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <returns><see langword="true"/> when every answer held.</returns>
    private static bool Calls(IRenderBackend backend, int width, int height)
    {
        using var other = new CpuRenderBackend(static (_, _, _) => { });
        using var foreign = other.Surfaces.Create(1, 1);
        using var picture = backend.Surfaces.Create(width, height);
        backend.Resize(new(width, height));
        var held = backend.Kind is RenderBackendKind.Direct3D11 or RenderBackendKind.Direct3D12 && picture.ByteSize == (long)width * height * PixelBytes;
        using (var pass = backend.BeginFrame())
        {
            held &= pass.Size == new SurfaceSize(width, height) && Refused(() => pass.DrawSurface(foreign, new(0, 0, width, height), false));
        }

        backend.Dispose();
        backend.Dispose();
        return held && !backend.IsAlive && Refused(() => backend.Resize(new(width, height)));
    }

    /// <summary>Checks that only a failed HRESULT is reported, by each backend's check.</summary>
    /// <param name="result">The HRESULT.</param>
    /// <returns><see langword="true"/> when it is reported exactly when negative.</returns>
    private static bool Checks(int result) =>
        Refused(() => HyperPresentation.Rendering.Direct3D.Interop.HResult.Check(result, "fuzz")) == (result < 0)
        && Refused(() => HyperPresentation.Rendering.Direct3D12.Interop.HResult.Check(result, "fuzz")) == (result < 0);

    /// <summary>Says whether something is refused with one of the documented errors.</summary>
    /// <param name="call">What is tried.</param>
    /// <returns><see langword="true"/> when it threw.</returns>
    private static bool Refused(Action call)
    {
        try
        {
            call();
            return false;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or ObjectDisposedException)
        {
            return true;
        }
    }
}
