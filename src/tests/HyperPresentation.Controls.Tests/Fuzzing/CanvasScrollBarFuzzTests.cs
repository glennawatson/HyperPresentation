// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the scroll bar of a canvas against the scroll state it is made from, the thumb it makes, and the records that hold a scroll state and a canvas frame.</summary>
public sealed class CanvasScrollBarFuzzTests
{
    /// <summary>The side of the window.</summary>
    private const int Side = 120;

    /// <summary>The largest extent or viewport.</summary>
    private const double Most = 500;

    /// <summary>Gets a size with sides that are not negative.</summary>
    private static Gen<ControlSize> Sizes { get; } = Gen.Select(Gen.Double[0, Most], Gen.Double[0, Most], static (width, height) => new ControlSize(width, height));

    /// <summary>Gets a size of any sides, missing and infinite numbers included.</summary>
    private static Gen<ControlSize> AnySizes { get; } = Gen.Select(FuzzValues.Double, FuzzValues.Double, static (width, height) => new ControlSize(width, height));

    /// <summary>Gets a box of any numbers.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Select(
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets a box a bar can have: finite, with sides that are not negative.</summary>
    private static Gen<LayoutRect> RealBoxes { get; } = Gen.Select(
        Gen.Double[-Most, Most],
        Gen.Double[-Most, Most],
        Gen.Double[0, Most],
        Gen.Double[0, Most],
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets a scroll state of any numbers.</summary>
    private static Gen<CanvasScrollState> ScrollStates { get; } = Gen.Select(
        AnySizes,
        AnySizes,
        FuzzValues.Double,
        FuzzValues.Double,
        static (extent, viewport, x, y) => new CanvasScrollState(extent, viewport, x, y));

    /// <summary>Gets a scroll bar of any numbers.</summary>
    private static Gen<CanvasScrollBar> Bars { get; } = Gen.Select(
        Boxes,
        Gen.Enum<Orientation>(),
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        static (box, axis, extent, shown, offset) => new CanvasScrollBar(box, axis, extent, shown, offset));

    /// <summary>Verifies the bar is made from the scroll state as the axis says, and its position and length pick the axis.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task From_AnyScrollState_TakesThePartOfTheStateForTheAxis()
    {
        var checkedCases = 0;
        Gen.Select(Sizes, Sizes, Gen.Double[0, Most], Gen.Double[0, Most], Gen.Bool, Boxes).Sample(
            (extent, viewport, x, y, vertical, probe) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var canvas = new Canvas();
                using var driver = new ElementDriver(canvas, Side, Side);
                _ = canvas.SetScrollState(new(extent, viewport, x, y));
                var axis = vertical ? Orientation.Vertical : Orientation.Horizontal;
                var bar = CanvasScrollBar.From(canvas, axis);
                var bounds = canvas.Bounds;
                var expected = vertical
                    ? new CanvasScrollBar(new(bounds.X + viewport.Width, bounds.Y, bounds.Width - viewport.Width, viewport.Height), axis, extent.Height, viewport.Height, y)
                    : new CanvasScrollBar(new(bounds.X, bounds.Y + viewport.Height, viewport.Width, bounds.Height - viewport.Height), axis, extent.Width, viewport.Width, x);
                return bar == expected
                    && FuzzNumbers.Same((float)bar.Position(probe.X, probe.Y), (float)(vertical ? probe.Y : probe.X))
                    && FuzzNumbers.Same((float)bar.Length(probe), (float)(vertical ? probe.Height : probe.Width));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies there is no thumb when everything shows or the bar has no length, and otherwise the thumb lies along the bar and fills its width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Thumb_AnyBar_IsNoneOrLiesAlongTheBar()
    {
        var checkedCases = 0;
        Gen.Select(RealBoxes, Gen.Bool, Gen.Double[0, Most], Gen.Double[0, Most], Gen.Double[0, Most]).Sample(
            (bounds, vertical, extent, shown, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(1, 1);
                var look = TestLook.For(frame.Shapes);
                var axis = vertical ? Orientation.Vertical : Orientation.Horizontal;
                var bar = new CanvasScrollBar(bounds, axis, extent, shown, Math.Min(offset, Math.Max(0, extent - shown)));
                var thumb = bar.Thumb(look);
                var none = !(extent > shown && bar.Length(bounds) > 0);
                return none ? thumb == default : AlongTheBar(bar, thumb);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the records that hold a scroll state, a bar and a frame compare by every part.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Records_AnyParts_CompareByEveryPart()
    {
        await Assert.That(static () => ScrollStates.Equality(static fields => fields
            .Compared(static (state, value) => state with { Extent = value }, AnySizes)
            .Compared(static (state, value) => state with { Viewport = value }, AnySizes)
            .Compared(static (state, value) => state with { X = value }, FuzzValues.Double)
            .Compared(static (state, value) => state with { Y = value }, FuzzValues.Double))).ThrowsNothing();

        await Assert.That(static () => Bars.Equality(static fields => fields
            .Compared(static (bar, value) => bar with { Bounds = value }, Boxes)
            .Compared(static (bar, value) => bar with { Axis = value }, Gen.Enum<Orientation>())
            .Compared(static (bar, value) => bar with { Extent = value }, FuzzValues.Double)
            .Compared(static (bar, value) => bar with { Shown = value }, FuzzValues.Double)
            .Compared(static (bar, value) => bar with { Offset = value }, FuzzValues.Double))).ThrowsNothing();
    }

    /// <summary>Verifies a frame hands back the parts it was made from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CanvasFrame_AnyParts_ReadBackWhatWasGiven()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Boxes, FuzzValues.Double, Gen.Bool).Sample(
            (bounds, clip, clock, keyboard) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(1, 1);
                var look = TestLook.For(frame.Shapes);
                var made = new CanvasFrame(bounds, clip, look, clock, keyboard);
                return made.Bounds == bounds && made.Clip == clip && ReferenceEquals(made.Look, look) && FuzzNumbers.Same((float)made.Clock, (float)clock) && made.HasKeyboard == keyboard;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Checks a thumb lies inside the bar along its axis and fills the bar across it.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="thumb">The thumb.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool AlongTheBar(in CanvasScrollBar bar, in LayoutRect thumb)
    {
        var bounds = bar.Bounds;
        var start = bar.Position(thumb.X, thumb.Y);
        var from = bar.Position(bounds.X, bounds.Y);
        var length = bar.Length(thumb);
        var across = bar.Axis == Orientation.Vertical ? thumb.Width : thumb.Height;
        var barAcross = bar.Axis == Orientation.Vertical ? bounds.Width : bounds.Height;
        return length >= 0 && start >= from - 1 && start + length <= from + bar.Length(bounds) + 1 && FuzzNumbers.Near(across, barAcross);
    }
}
