// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Layout;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the small values the render backends share: pixel clips, premultiplied colours and the chosen backend.</summary>
public sealed class RenderingValuesFuzzTests
{
    /// <summary>The largest side of a generated frame.</summary>
    private const int MostSide = 500;

    /// <summary>The furthest a generated area reaches from the frame.</summary>
    private const double Far = 2_000;

    /// <summary>The largest product of two colour channels.</summary>
    private const int MostProduct = 255 * 255;

    /// <summary>The largest value of a colour channel.</summary>
    private const double ChannelMax = 255;

    /// <summary>Verifies that any area clips to whole pixels inside the frame that hold every pixel of the frame the area touches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyArea_ClipsToPixelsInsideTheFrame()
    {
        var checkedCases = 0;
        var side = Gen.Int[0, MostSide];
        var place = Gen.Double[-Far, Far];
        var length = Gen.Double[0, Far];
        var areas = Gen.Select(place, place, length, length, static (x, y, width, height) => new LayoutRect(x, y, width, height));
        Gen.Select(areas, side, side).Sample(
            (area, width, height) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var clip = PixelClip.Of(area, width, height);
                return clip.Width >= 0 && clip.Height >= 0
                    && clip.Left >= 0 && clip.Top >= 0 && clip.Right <= width && clip.Bottom <= height
                    && clip.Left <= Math.Max(0, Math.Min(width, area.X)) && clip.Top <= Math.Max(0, Math.Min(height, area.Y))
                    && clip.Right >= Math.Min(width, area.X + area.Width) && clip.Bottom >= Math.Min(height, area.Y + area.Height)
                    && !PixelClip.Changed(area, area) && !PixelClip.Changed(null, null) && PixelClip.Changed(area, null);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that dividing by 255 rounds to the nearest whole number for any product of two channels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyProduct_DividesBy255ToTheNearest()
    {
        var checkedCases = 0;
        Gen.Int[0, MostProduct].Sample(
            product =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return PremultipliedColor.DivideBy255(product) == (int)Math.Round(product / ChannelMax);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that swapping red and blue undoes itself, and that the vertex and image forms of any colour agree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColour_SwapsBackAndKeepsItsAlpha()
    {
        var checkedCases = 0;
        Gen.UInt.Sample(
            argb =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var swapped = PremultipliedColor.SwapRedBlue(argb);
                var image = PremultipliedColor.ToBgraImageColor(argb);
                var premultiplied = PremultipliedColor.FromArgb(argb);
                return PremultipliedColor.SwapRedBlue(swapped) == argb
                    && PremultipliedColor.ToVertexColor(argb) == PremultipliedColor.SwapRedBlue(premultiplied)
                    && image == new ImageColor((byte)argb, (byte)(argb >> 8), (byte)(argb >> 16), (byte)(argb >> 24)) && premultiplied >> 24 == argb >> 24;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that any chosen backend keeps what it was made from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChoice_KeepsItsBackendAndHowItWasChosen()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            fellBack =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var backend = new CpuRenderBackend(static (_, _, _) => { });
                var choice = new BackendChoice(backend, fellBack);
                var (kept, how) = choice;
                var other = choice with { FellBack = !fellBack };
                return ReferenceEquals(kept, backend) && how == fellBack && choice == new BackendChoice(backend, fellBack) && choice != other;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
