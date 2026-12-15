// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Draws generated runs of frames on the Direct3D 11 and 12 backends beside the CPU backend, and presents generated sizes to
/// real windows. Skips off Windows, and the window runs where no desktop can be presented to.
/// </summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Direct3DFrameSequenceFuzzTests
{
    /// <summary>Why a test skips off Windows.</summary>
    private const string WindowsOnly = "Direct3D only runs on Windows.";

    /// <summary>Why a window test skips without a desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop for a swap chain to present to.";

    /// <summary>The largest side of a window's frame.</summary>
    private const int MostSide = 96;

    /// <summary>The most frames presented to one window.</summary>
    private const int MostFrames = 6;

    /// <summary>The windows made by each window test.</summary>
    private const int WindowRuns = 12;

    /// <summary>Any run of frames draws on Direct3D 11 what the CPU backend draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_OnDirect3D11_MatchesTheCpuBackend()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var checkedCases = 0;
        FrameSequences.Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var gpu = new Direct3DRenderBackend();
                return FrameSequences.Match(run, new(gpu, gpu.ReadPixels, () => gpu.Size), static _ => false);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Any run of frames draws on Direct3D 12 what the CPU backend draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfFrames_OnDirect3D12_MatchesTheCpuBackend()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        var checkedCases = 0;
        FrameSequences.Runs.Sample(
            run =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var gpu = new Direct3D12RenderBackend();
                return FrameSequences.Match(run, new(gpu, gpu.ReadPixels, () => gpu.Size), static _ => false);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Any sizes presented to a window are taken, and a window's backend keeps no frame to read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySizesPresentedToAWindow_AreTaken()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostSide], Gen.Int[0, MostSide], Gen.UInt, static (width, height, color) => new Frame(width, height, color)).Array[1, MostFrames].Sample(
            frames =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
                bool first;
                using (var older = new Direct3DRenderBackend((nint)window.WindowHandle))
                {
                    first = Present(older, () => older.Size.IsEmpty, frames) && RefusesToRead(older);
                }

                using var newer = new Direct3D12RenderBackend((nint)window.WindowHandle);
                return first && Present(newer, () => newer.Size.IsEmpty, frames) && RefusesToRead(newer);
            },
            iter: WindowRuns,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(WindowRuns);
    }

    /// <summary>Checks a backend that draws to a window will not give its frame back.</summary>
    /// <param name="backend">The backend.</param>
    /// <returns><see langword="true"/> when it refused, or has no frame.</returns>
    private static bool RefusesToRead(IRenderBackend backend)
    {
        var pixels = new byte[MostSide * MostSide * sizeof(uint)];
        try
        {
            switch (backend)
            {
                case Direct3DRenderBackend older when !older.Size.IsEmpty:
                {
                    older.ReadPixels(pixels);
                    return false;
                }

                case Direct3D12RenderBackend newer when !newer.Size.IsEmpty:
                {
                    newer.ReadPixels(pixels);
                    return false;
                }

                default:
                {
                    return true;
                }
            }
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Presents generated frames at generated sizes.</summary>
    /// <param name="backend">A backend drawing to a window.</param>
    /// <param name="drawsNothing">Says whether the backend has no frame to draw.</param>
    /// <param name="frames">The width, height and colour of each frame.</param>
    /// <returns><see langword="true"/> when the backend took every size.</returns>
    private static bool Present(IRenderBackend backend, Func<bool> drawsNothing, Frame[] frames)
    {
        foreach (var frame in frames)
        {
            var size = new SurfaceSize(frame.Width, frame.Height);
            backend.Resize(size);
            using var pass = backend.BeginFrame();
            pass.Clear(frame.Color);
            pass.FillRect(new(0, 0, frame.Width, frame.Height), ~frame.Color);
            if (drawsNothing() != size.IsEmpty)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One frame presented to a window.</summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    /// <param name="Color">The colour it is cleared to.</param>
    private sealed record Frame(int Width, int Height, uint Color);
}
