// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks the CPU backend and its surfaces against any sizes and any draws: sizes no array can hold are refused before anything
/// is allocated, and any run of draws, however far outside the frame or however odd its numbers, leaves a frame of the right size.
/// </summary>
public sealed class CpuRenderBackendFuzzTests
{
    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The largest side of a small frame or surface.</summary>
    private const int SmallSide = 24;

    /// <summary>How far past the frame a drawn area reaches.</summary>
    private const double Reach = 64;

    /// <summary>The smallest large side: four bytes a pixel times this is more than one array holds.</summary>
    private const int LargeSide = 1 << 30;

    /// <summary>The most draws in one frame.</summary>
    private const int MostDraws = 24;

    /// <summary>The kinds of draw a frame is made of.</summary>
    private enum DrawKind
    {
        /// <summary>Clears the frame.</summary>
        Clear = 0,

        /// <summary>Fills an area.</summary>
        Fill = 1,

        /// <summary>Draws a surface into an area.</summary>
        Surface = 2,

        /// <summary>Clips to an area.</summary>
        Clip = 3,

        /// <summary>Stops clipping.</summary>
        Unclip = 4,

        /// <summary>Sets the opacity.</summary>
        Fade = 5,

        /// <summary>Starts a kept trial and group.</summary>
        Keep = 6,

        /// <summary>Ends a kept group and trial.</summary>
        Release = 7,
    }

    /// <summary>
    /// Gets a side: mostly small, sometimes zero, negative, or so large that any frame with it cannot fit in one array. Sizes
    /// that fit but come near the limit are left out: each would allocate gigabytes on every thread the check runs on.
    /// </summary>
    private static Gen<int> Side { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[1, SmallSide]),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Int[int.MinValue, 0], Gen.Int[LargeSide, int.MaxValue])));

    /// <summary>Gets a coordinate: mostly near the frame, sometimes not a number, infinite or huge.</summary>
    private static Gen<double> Coordinate { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Double[-Reach, SmallSide + Reach]),
        (FuzzCounts.Rare, Gen.OneOf(Gen.Const(double.NaN), Gen.Const(double.PositiveInfinity), Gen.Const(double.NegativeInfinity), Gen.Double)));

    /// <summary>Gets an area to draw in.</summary>
    private static Gen<LayoutRect> Area { get; } = Gen.Select(Coordinate, Coordinate, Coordinate, Coordinate, static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets one draw: its kind, its area, a colour and an opacity.</summary>
    private static Gen<DrawStep> Draws { get; } =
        Gen.Select(
            Gen.Enum<DrawKind>(),
            Area,
            Gen.UInt,
            Gen.Frequency((FuzzCounts.Common, Gen.Double.Unit), (FuzzCounts.Rare, Coordinate)),
            static (kind, area, color, opacity) => new DrawStep(kind, area, color, opacity));

    /// <summary>Verifies that a resize takes every size an array can hold and refuses, before allocating, every size it cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Resize_TakesExactlyTheSizesAnArrayHolds()
    {
        var checkedCases = 0;
        Gen.Select(Side, Side).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                var size = new SurfaceSize(width, height);
                var fits = size.IsEmpty || (long)width * height <= Array.MaxLength / PixelBytes;
                try
                {
                    backend.Resize(size);
                    var expected = size.IsEmpty ? default : size;
                    return fits && backend.Size == expected && backend.FramePixels.Length == (long)expected.Width * PixelBytes * expected.Height;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !fits && backend.Size == default;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a surface takes every size an array can hold and refuses every size it cannot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Surface_TakesExactlyTheSizesAnArrayHolds()
    {
        var checkedCases = 0;
        var factory = new CpuSurfaceFactory();
        Gen.Select(Side, Side).Sample(
            (width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fits = width > 0 && height > 0 && (long)width * height <= Array.MaxLength / PixelBytes;
                try
                {
                    using var surface = (CpuPixelSurface)factory.Create(width, height);
                    return fits && surface.Pixels.Length == width * PixelBytes * height && surface.ByteSize == surface.Pixels.Length;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return !fits;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that any run of clears, fills, surface draws, clips, opacities and kept groups, with any numbers, draws without
    /// failing and presents frames of the frame's size, and that a frame that starts with a clear presents the same pixels
    /// whatever the frames before it drew, so the kept pixels and changed areas carried between frames never show.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDraws_AFrameThatStartsClearIgnoresTheFramesBefore()
    {
        var checkedCases = 0;
        var runs = Gen.Select(Draws.Array[0, MostDraws], Draws.Array[0, MostDraws], Gen.Int[0, 2]);
        Gen.Select(Gen.Int[1, SmallSide], Gen.Int[1, SmallSide], runs, Gen.UInt, Gen.Byte.Array[SmallSide * SmallSide * PixelBytes]).Sample(
            (width, height, run, clear, content) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var (before, draws, repeats) = run;
                var fresh = Present(width, height, content, clear, [], draws);
                var after = Present(width, height, content, clear, [.. Enumerable.Repeat(before, repeats), draws], draws);
                return fresh.Length == width * PixelBytes * height && fresh.AsSpan().SequenceEqual(after);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Draws frames on a new backend and gives the pixels of the last frame, which starts with a clear.</summary>
    /// <param name="width">The frame width.</param>
    /// <param name="height">The frame height.</param>
    /// <param name="content">The surface's pixels.</param>
    /// <param name="clear">The colour the last frame clears to.</param>
    /// <param name="earlier">The runs of draws of the frames before the last.</param>
    /// <param name="draws">The draws of the last frame, after its clear.</param>
    /// <returns>The pixels the last frame presented, or none when a frame was presented at the wrong size.</returns>
    private static byte[] Present(int width, int height, byte[] content, uint clear, DrawStep[][] earlier, DrawStep[] draws)
    {
        byte[] last = [];
        var wrongSize = false;
        using var backend = new CpuRenderBackend((pixels, size, stride) =>
        {
            wrongSize |= stride != size.Width * PixelBytes || pixels.Length != stride * size.Height;
            last = pixels.ToArray();
        });
        using var surface = backend.Surfaces.Create(Math.Max(1, width >> 1), Math.Max(1, height >> 1));
        _ = surface.Write(content, static (target, in bytes) =>
        {
            bytes.AsSpan(0, Math.Min(bytes.Length, target.Pixels.Length)).CopyTo(target.Pixels);
            return true;
        });
        backend.Resize(new(width, height));
        foreach (var run in earlier)
        {
            Draw(backend, surface, run);
        }

        Draw(backend, surface, [new(DrawKind.Clear, default, clear, 1), .. draws]);
        return wrongSize ? [] : last;
    }

    /// <summary>Draws one frame of a run of draws.</summary>
    /// <param name="backend">The backend.</param>
    /// <param name="surface">The surface the surface draws use.</param>
    /// <param name="draws">The draws.</param>
    private static void Draw(CpuRenderBackend backend, IRenderSurface surface, DrawStep[] draws)
    {
        using var pass = backend.BeginFrame();
        foreach (var (kind, area, color, opacity) in draws)
        {
            switch (kind)
            {
                case DrawKind.Clear:
                {
                    pass.Clear(color);
                    break;
                }

                case DrawKind.Fill:
                {
                    pass.FillRect(area, color);
                    break;
                }

                case DrawKind.Surface:
                {
                    pass.DrawSurface(surface, area, (color & 1) != 0);
                    break;
                }

                case DrawKind.Clip:
                {
                    pass.SetClip(area);
                    break;
                }

                case DrawKind.Unclip:
                {
                    pass.ClearClip();
                    break;
                }

                case DrawKind.Fade:
                {
                    pass.SetOpacity(opacity);
                    break;
                }

                case DrawKind.Keep:
                {
                    _ = pass.BeginKeptTrial();
                    pass.BeginKeptGroup();
                    break;
                }

                default:
                {
                    pass.EndKeptGroup();
                    _ = pass.EndKeptTrial();
                    break;
                }
            }
        }
    }

    /// <summary>One draw of a frame.</summary>
    /// <param name="Kind">What the draw does.</param>
    /// <param name="Area">The area it draws in or clips to.</param>
    /// <param name="Color">The colour it draws with.</param>
    /// <param name="Opacity">The opacity it sets.</param>
    private readonly record struct DrawStep(DrawKind Kind, LayoutRect Area, uint Color, double Opacity);
}
