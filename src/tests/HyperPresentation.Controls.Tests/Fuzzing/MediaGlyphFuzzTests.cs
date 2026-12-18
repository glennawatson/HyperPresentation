// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the play and pause pictures draw only inside the box they are given, for any box, and that a big enough box gets ink.</summary>
public sealed class MediaGlyphFuzzTests
{
    /// <summary>The side of the frame.</summary>
    private const int Side = 64;

    /// <summary>The ink colour, which is not the white of the cleared frame.</summary>
    private const uint Ink = 0xFF112233;

    /// <summary>The smallest box side that is sure to get ink.</summary>
    private const double Big = 12;

    /// <summary>The left edge of the box with no room.</summary>
    private const double TurnedLeft = 3;

    /// <summary>The top edge of the box with no room.</summary>
    private const double TurnedTop = 42;

    /// <summary>The width of the box with no room, below nothing.</summary>
    private const double TurnedWidth = -2;

    /// <summary>The height of the box with no room.</summary>
    private const double TurnedHeight = 2000;

    /// <summary>Gets a box turned inside out across and very tall, which has no room.</summary>
    private static LayoutRect Turned { get; } = new(TurnedLeft, TurnedTop, TurnedWidth, TurnedHeight);

    /// <summary>Gets a box that may start outside the frame and have any non-negative size, or be missing or huge.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.Double[-Side, Side], Gen.Double[-Side, Side], Gen.Double[0, Side], Gen.Double[0, Side], Make)),
        (FuzzCounts.Rare, Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, Make)));

    /// <summary>Verifies nothing is drawn outside the box and a box with room on both sides gets some ink, for both pictures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Paint_AnyBox_DrawsOnlyInsideTheBox()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Gen.Bool).Sample(
            (box, isPause) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(Side, Side);
                using (var pass = frame.Backend.BeginFrame())
                {
                    pass.Clear(uint.MaxValue);
                    ((IToolIcon)new MediaGlyph(isPause)).Paint(pass, box, Ink);
                }

                var inked = 0;
                for (var y = 0; y < Side; y++)
                {
                    for (var x = 0; x < Side; x++)
                    {
                        if (frame.Pixel(x, y) == uint.MaxValue)
                        {
                            continue;
                        }

                        inked++;
                        if (x < Math.Floor(box.X) - 1 || x > Math.Ceiling(box.Right) + 1 || y < Math.Floor(box.Y) - 1 || y > Math.Ceiling(box.Bottom) + 1)
                        {
                            return false;
                        }
                    }
                }

                var roomy = box.Width >= Big && box.Height >= Big && box.X >= 0 && box.Y >= 0 && box.Right <= Side && box.Bottom <= Side;
                return !roomy || inked > 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies a box without area gets no ink, and a huge box is drawn in time bounded by the frame.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="isInked">Whether the box covers any of the frame.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0.075, -7D, 499D, false)]
    [Arguments(-1D, double.MinValue, 0D, false)]
    [Arguments(0D, double.MaxValue, double.MaxValue, false)]
    [Arguments(0D, 40D, 1_000_000_000D, true)]
    public async Task Paint_AwkwardBox_DrawsOnlyWhatFits(double x, double width, double height, bool isInked)
    {
        using var frame = new CpuFrame(Side, Side);
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
            ((IToolIcon)new MediaGlyph(false)).Paint(pass, new(x, 0, width, height), Ink);
        }

        var inked = false;
        for (var row = 0; row < Side; row++)
        {
            for (var column = 0; column < Side; column++)
            {
                inked |= frame.Pixel(column, row) != uint.MaxValue;
            }
        }

        await Assert.That(inked).IsEqualTo(isInked);
    }

    /// <summary>Verifies that a box with a negative width and a great height, which has no room, gets no ink.</summary>
    /// <param name="isPause">Which picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Paint_ABoxWithNoRoom_DrawsNothing(bool isPause)
    {
        using var frame = new CpuFrame(Side, Side);
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(uint.MaxValue);
            ((IToolIcon)new MediaGlyph(isPause)).Paint(pass, Turned, Ink);
        }

        var inked = 0;
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                inked += frame.Pixel(x, y) == uint.MaxValue ? 0 : 1;
            }
        }

        await Assert.That(inked).IsEqualTo(0);
    }

    /// <summary>Verifies the glyph reports the picture it was made for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task IsPause_AnyChoice_ReadsBack()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            isPause =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new MediaGlyph(isPause).IsPause == isPause;
            },
            iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes a box.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The box.</returns>
    private static LayoutRect Make(double x, double y, double width, double height) => new(x, y, width, height);
}
