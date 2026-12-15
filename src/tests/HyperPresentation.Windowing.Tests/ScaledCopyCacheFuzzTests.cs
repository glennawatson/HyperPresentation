// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Draws surfaces through a scaled copy cache into frames of any length and shape, across frames, writing and letting go of the
/// surfaces between draws, and checks each draw returns or refuses its arguments and never writes outside the frame it was given.
/// </summary>
public sealed class ScaledCopyCacheFuzzTests
{
    /// <summary>The largest side of a frame or surface.</summary>
    private const int MostSide = 64;

    /// <summary>How far a place, size or clip edge reaches past the largest side.</summary>
    private const int Reach = 128;

    /// <summary>The smallest size or side tried, below zero.</summary>
    private const int Below = -2;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The most draws in one case.</summary>
    private const int MostDraws = 12;

    /// <summary>The bytes kept past the frame to catch a write beyond it.</summary>
    private const int Guard = 64;

    /// <summary>The value the guard bytes hold.</summary>
    private const byte GuardValue = 0xA5;

    /// <summary>The pictures drawn large, more than the cache holds scalings of.</summary>
    private const int LargePictures = 24;

    /// <summary>The largest side of a kept scaling.</summary>
    private const int LargestKept = 512;

    /// <summary>The most scalings of that size the cache holds once nothing draws them.</summary>
    private const int MostHeld = 17;

    /// <summary>The most frames of one run of large scalings.</summary>
    private const int MostFrames = 6;

    /// <summary>The side of the frame and of the large pictures' sources.</summary>
    private const int SmallSide = 4;

    /// <summary>What a step does.</summary>
    private enum StepKind
    {
        /// <summary>Draws the surface.</summary>
        Draw = 0,

        /// <summary>Ends the frame.</summary>
        EndFrame = 1,

        /// <summary>Writes the surface's pixels again.</summary>
        Write = 2,

        /// <summary>Lets the surface go.</summary>
        Dispose = 3,
    }

    /// <summary>Gets places, sizes and clip edges, inside, outside and past the largest frame.</summary>
    private static Gen<int> Edges { get; } = Gen.Int[-MostSide, Reach];

    /// <summary>Gets clips of any edges, or none.</summary>
    private static Gen<PixelClip?> Clips { get; } = Gen.Select(
        Gen.Bool,
        Edges,
        Edges,
        Edges,
        Edges,
        static (clipped, left, top, right, bottom) => clipped ? new PixelClip(left, top, right, bottom) : (PixelClip?)null);

    /// <summary>Gets requests of any place, size and clip.</summary>
    private static Gen<BlitRequest> Requests { get; } = Gen.Select(
        Edges,
        Edges,
        Gen.Int[Below, Reach],
        Gen.Int[Below, Reach],
        Gen.Bool,
        Gen.Bool,
        Clips,
        static (x, y, width, height, smooth, opaque, clip) => new BlitRequest(x, y, width, height, smooth, opaque) { Clip = clip });

    /// <summary>Gets frame shapes of any width, height and row length, some longer or shorter than the frame's bytes.</summary>
    private static Gen<PixelGrid> Grids { get; } = Gen.Select(
        Gen.Int[Below, MostSide],
        Gen.Int[Below, MostSide],
        Gen.Int[-PixelBytes, Reach * PixelBytes],
        static (width, height, stride) => new PixelGrid(width, height, stride));

    /// <summary>Gets one case: a frame, its shape, a surface's size and the steps.</summary>
    private static Gen<CacheCase> Cases { get; } = Gen.Select(
        Gen.Int[0, MostSide * MostSide * PixelBytes],
        Grids,
        Gen.Int[1, MostSide],
        Gen.Int[1, MostSide],
        Gen.Select(Gen.Enum<StepKind>(), Requests, static (kind, request) => new CacheStep(kind, request)).Array[1, MostDraws],
        static (length, grid, width, height, steps) => new CacheCase(length, grid, width, height, steps));

    /// <summary>Verifies that any draws through the cache return or refuse their arguments and never write past the frame.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDraws_ReturnOrRefuse_AndStayInTheFrame()
    {
        var overran = 0;
        Cases.Sample(
            fuzz =>
            {
                if (!Run(fuzz))
                {
                    _ = Interlocked.Increment(ref overran);
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(overran).IsEqualTo(0);
    }

    /// <summary>Verifies large scalings draw their pictures however many are held, and are dropped to the limit once undrawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyLargeScalings_DrawTheirPictures_AndStayWithinTheLimit()
    {
        var checkedCases = 0;
        var drawnSets = Gen.Frequency((FuzzCounts.Common, Gen.Int[0, (1 << LargePictures) - 1]), (FuzzCounts.Common, Gen.Const((1 << LargePictures) - 1)), (FuzzCounts.Rare, Gen.Const(0)));
        drawnSets.Array[1, MostFrames].Sample(
            frames =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return DrawsLarge(frames);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Draws frames of large scalings, then a frame that draws none.</summary>
    /// <param name="frames">The pictures each frame draws, one bit each.</param>
    /// <returns><see langword="true"/> when every draw showed its picture and the cache kept to its limit.</returns>
    private static bool DrawsLarge(int[] frames)
    {
        using var cache = new ScaledCopyCache();
        var surfaces = new CpuPixelSurface[LargePictures];
        for (var i = 0; i < surfaces.Length; i++)
        {
            surfaces[i] = new(SmallSide, SmallSide);
            _ = surfaces[i].Write(
                i,
                static (target, in value) =>
                {
                    target.Pixels.Fill((byte)(value + 1));
                    return true;
                });
        }

        var shown = true;
        foreach (var drawn in frames)
        {
            shown &= DrawSet(cache, surfaces, drawn);
            cache.EndFrame();
        }

        cache.EndFrame();
        shown &= cache.Count <= MostHeld;
        foreach (var surface in surfaces)
        {
            surface.Dispose();
        }

        return shown;
    }

    /// <summary>Draws one frame's scalings.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="surfaces">The pictures.</param>
    /// <param name="drawn">The pictures to draw, one bit each.</param>
    /// <returns><see langword="true"/> when each showed its own colour.</returns>
    private static bool DrawSet(ScaledCopyCache cache, CpuPixelSurface[] surfaces, int drawn)
    {
        var frame = new byte[SmallSide * SmallSide * PixelBytes];
        var grid = new PixelGrid(SmallSide, SmallSide, SmallSide * PixelBytes);
        var shown = true;
        for (var i = 0; i < surfaces.Length; i++)
        {
            if ((drawn & (1 << i)) == 0)
            {
                continue;
            }

            var request = new BlitRequest(0, 0, LargestKept - i, LargestKept, true, true);
            shown &= cache.TryDraw(frame, grid, surfaces[i], request) && !frame.AsSpan().ContainsAnyExcept((byte)(i + 1));
        }

        return shown;
    }

    /// <summary>Runs one case.</summary>
    /// <param name="fuzz">The case.</param>
    /// <returns><see langword="true"/> when the guard bytes past the frame were left alone.</returns>
    private static bool Run(CacheCase fuzz)
    {
        var buffer = new byte[fuzz.FrameLength + Guard];
        buffer.AsSpan(fuzz.FrameLength).Fill(GuardValue);
        using var cache = new ScaledCopyCache();
        var surface = new CpuPixelSurface(fuzz.SurfaceWidth, fuzz.SurfaceHeight);
        try
        {
            foreach (var step in fuzz.Steps)
            {
                Take(cache, surface, buffer.AsSpan(0, fuzz.FrameLength), fuzz.Grid, step);
            }
        }
        finally
        {
            // A step may already have let the surface go; letting it go again does nothing.
            surface.Dispose();
        }

        return !buffer.AsSpan(fuzz.FrameLength).ContainsAnyExcept(GuardValue);
    }

    /// <summary>Takes one step.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="surface">The surface.</param>
    /// <param name="frame">The frame.</param>
    /// <param name="grid">The frame's shape as the draw is told it.</param>
    /// <param name="step">The step.</param>
    private static void Take(ScaledCopyCache cache, CpuPixelSurface surface, Span<byte> frame, PixelGrid grid, CacheStep step)
    {
        switch (step.Kind)
        {
            case StepKind.Draw:
            {
                try
                {
                    _ = cache.TryDraw(frame, grid, surface, step.Request);
                }
                catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                {
                    // A frame shorter than its shape, or a surface let go, is refused.
                }

                break;
            }

            case StepKind.EndFrame:
            {
                cache.EndFrame();
                break;
            }

            case StepKind.Write:
            {
                Refusals.Allow(() => _ = surface.Write(step.Request.X, static (target, in x) =>
                {
                    target.Pixels.Fill((byte)x);
                    return true;
                }));
                break;
            }

            default:
            {
                surface.Dispose();
                break;
            }
        }
    }

    /// <summary>One step of a case.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Request">The draw's request, or the value written.</param>
    private sealed record CacheStep(StepKind Kind, BlitRequest Request);

    /// <summary>One case.</summary>
    /// <param name="FrameLength">The frame's length in bytes.</param>
    /// <param name="Grid">The frame's shape as the draws are told it.</param>
    /// <param name="SurfaceWidth">The surface's width.</param>
    /// <param name="SurfaceHeight">The surface's height.</param>
    /// <param name="Steps">The steps.</param>
    private sealed record CacheCase(int FrameLength, PixelGrid Grid, int SurfaceWidth, int SurfaceHeight, CacheStep[] Steps);
}
