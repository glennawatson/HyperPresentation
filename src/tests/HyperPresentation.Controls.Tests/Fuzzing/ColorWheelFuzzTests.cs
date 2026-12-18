// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the geometry of the colour wheel: its disc fits its box, hue and saturation stay in range, and a handle reads back as the colour it was placed for.</summary>
public sealed class ColorWheelFuzzTests
{
    /// <summary>The largest coordinate tried.</summary>
    private const double Reach = 5_000;

    /// <summary>The lowest coordinate tried, a little outside the box.</summary>
    private const double Below = -10;

    /// <summary>The largest handle size tried for a box.</summary>
    private const double MostHandle = 100;

    /// <summary>The smallest disc whose handle reads back within a pixel's rounding.</summary>
    private const int ReadableDiameter = 200;

    /// <summary>The largest disc tried, in times the smallest readable one.</summary>
    private const int DiscRange = 4;

    /// <summary>The most a handle's place may differ, in pixels, from the place it was asked for once rounded.</summary>
    private const double RoundingPixels = 1.5;

    /// <summary>A distance so small that its angle plus a full turn rounds to a full turn.</summary>
    private const double TinyOffset = 1e-15;

    /// <summary>The share of a pixel a rounded place may be out by.</summary>
    private const double HalfPixel = 0.5;

    /// <summary>The number of halves in a whole.</summary>
    private const double Two = 2;

    /// <summary>The largest handle size tried for a placed handle.</summary>
    private const int MostHandleSide = 40;

    /// <summary>The lowest saturation tried for a placed handle, high enough that the hue is well defined.</summary>
    private const double LowestSaturation = 0.5;

    /// <summary>Gets a coordinate or size, from slightly negative to large.</summary>
    private static Gen<double> Lengths { get; } = Gen.Double[Below, Reach];

    /// <summary>Gets a box of any position and size, including empty and negative sizes.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Select(Lengths, Lengths, Lengths, Lengths, static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets a wheel whose disc is large enough to read handle places back from.</summary>
    private static Gen<ColorWheel> BigWheels { get; } = Gen.Select(
        Lengths,
        Lengths,
        Gen.Int[ReadableDiameter, ReadableDiameter * DiscRange],
        static (x, y, diameter) => new ColorWheel(x, y, diameter));

    /// <summary>Verifies that the wheel of a box is centred in it, never wider than the box less the handle, and empty when the box is too small.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_AnyBox_FitsInsideItLeavingRoomForTheHandle()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Gen.Double[0, MostHandle]).Sample(
            (box, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wheel = ColorWheel.Of(box, handle);
                var allowed = Math.Max(0, Math.Min(box.Width, box.Height) - handle);
                return wheel.Diameter >= 0
                    && wheel.Diameter <= allowed
                    && wheel.Diameter > allowed - 1
                    && FuzzNumbers.Near(wheel.X, box.X + (box.Width / Two))
                    && FuzzNumbers.Near(wheel.Y, box.Y + (box.Height / Two));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a box with an infinite or missing number gives a wheel with no negative disc rather than throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Of_AwkwardBox_NeverThrowsAndNeverGivesANegativeDisc()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, FuzzValues.Double, FuzzValues.Double).Sample(
            (x, y, width, height, handle) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return ColorWheel.Of(new(x, y, width, height), handle).Diameter >= 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that hue is a share of a turn from 0 up to but not including 1, whichever point is asked about, and is 0 to the right of the middle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task HueAt_AnyPoint_IsAShareOfATurn()
    {
        var checkedCases = 0;
        Gen.Select(BigWheels, Lengths, Lengths).Sample(
            (wheel, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var hue = wheel.HueAt(x, y);
                return hue is >= 0 and < 1 && FuzzNumbers.Near(wheel.HueAt(wheel.X + 1 + Math.Abs(x), wheel.Y), 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>
    /// Verifies that a point a hair below the right-hand axis has hue 0 and not a whole turn. The fuzz test above found it: the tiny
    /// negative angle plus a full turn rounded up to exactly one turn.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HueAt_AHairBelowTheRightHandAxis_IsZeroNotAWholeTurn()
    {
        var wheel = new ColorWheel(0, 0, ReadableDiameter);

        var hue = wheel.HueAt(ReadableDiameter, -TinyOffset);

        await Assert.That(hue).IsEqualTo(0).Within(FuzzNumbers.Tolerance);
    }

    /// <summary>Verifies that saturation stays from 0 to 1, is 0 in the middle and at full far out, and is 0 when the disc is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SaturationAt_AnyPoint_StaysFromZeroToOne()
    {
        var checkedCases = 0;
        Gen.Select(BigWheels, Lengths, Lengths, Gen.Double[0, MostHandle]).Sample(
            (wheel, x, y, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var empty = new ColorWheel(wheel.X, wheel.Y, 0);
                return wheel.SaturationAt(x, y) is >= 0 and <= 1
                    && FuzzNumbers.Near(wheel.SaturationAt(wheel.X, wheel.Y), 0)
                    && FuzzNumbers.Near(wheel.SaturationAt(wheel.X + wheel.Radius + offset, wheel.Y), 1)
                    && FuzzNumbers.Near(empty.SaturationAt(x, y), 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a handle placed for a hue and saturation reads back as about that hue and saturation, to within the pixel it was rounded to.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task HandleBox_ReadsBackAsTheHueAndSaturationItWasPlacedFor()
    {
        var checkedCases = 0;
        Gen.Select(BigWheels, Gen.Double.Unit, Gen.Double[LowestSaturation, 1], Gen.Int[1, MostHandleSide]).Sample(
            (wheel, hue, saturation, size) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var box = wheel.HandleBox(hue, saturation, size);
                var middleX = box.X + (box.Width / Two);
                var middleY = box.Y + (box.Height / Two);
                var slack = RoundingPixels / wheel.Radius;
                var turn = Math.Abs(wheel.HueAt(middleX, middleY) - hue);
                return FuzzNumbers.Near(box.Width, size)
                    && FuzzNumbers.Near(box.Height, size)
                    && Math.Min(turn, 1 - turn) <= slack
                    && FuzzNumbers.Near(wheel.SaturationAt(middleX, middleY), saturation, slack);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the disc's box is a square of the diameter, centred on the wheel to within a rounded pixel, and that the radius is half the diameter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Box_IsASquareOfTheDiameter()
    {
        var checkedCases = 0;
        Gen.Select(Lengths, Lengths, Gen.Int[0, ReadableDiameter * DiscRange]).Sample(
            (x, y, diameter) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var wheel = new ColorWheel(x, y, diameter);
                var box = wheel.Box();
                return FuzzNumbers.Near(box.Width, diameter)
                    && FuzzNumbers.Near(box.Height, diameter)
                    && FuzzNumbers.Near(wheel.Radius * Two, diameter)
                    && FuzzNumbers.Near(box.X + wheel.Radius, x, HalfPixel + FuzzNumbers.Tolerance);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
