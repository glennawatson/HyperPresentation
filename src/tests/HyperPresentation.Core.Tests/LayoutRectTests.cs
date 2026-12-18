// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests;

/// <summary>Checks the edges, hit test, overlap and growth of a layout rectangle.</summary>
public sealed class LayoutRectTests
{
    /// <summary>The left edge of the rectangle the example tests use.</summary>
    private const double Left = 10;

    /// <summary>The top edge of the rectangle the example tests use.</summary>
    private const double Top = 20;

    /// <summary>The width of the rectangle the example tests use.</summary>
    private const double Wide = 30;

    /// <summary>The height of the rectangle the example tests use.</summary>
    private const double High = 40;

    /// <summary>A distance inside the rectangle from an edge.</summary>
    private const double Inside = 5;

    /// <summary>A distance outside the rectangle from an edge.</summary>
    private const double Outside = 1;

    /// <summary>How far one rectangle overlaps another in the overlap tests.</summary>
    private const double Overlap = 15;

    /// <summary>The distance the grow tests move each edge by.</summary>
    private const double Grow = 3;

    /// <summary>The distance the grow tests move the top and bottom edges by.</summary>
    private const double GrowDown = 7;

    /// <summary>The number of sides a distance is added at when a rectangle grows, one at each end of an axis.</summary>
    private const double Sides = 2;

    /// <summary>The largest edge or size the property tests draw.</summary>
    private const int Range = 1_000;

    /// <summary>Gets a whole number in the range the property tests use, as a double: sums and differences of whole numbers are exact, so the properties hold with no allowance for rounding.</summary>
    private static Gen<double> Whole { get; } = Gen.Int[-Range, Range].Select(static value => (double)value);

    /// <summary>Gets a rectangle on whole numbers in a range wide enough to overlap often, with sizes from 0 up.</summary>
    private static Gen<LayoutRect> Rects { get; } = Gen.Select(
        Whole,
        Whole,
        Gen.Int[0, Range].Select(static value => (double)value),
        Gen.Int[0, Range].Select(static value => (double)value),
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets a rectangle of any numbers at all, including NaN, infinity and negative sizes.</summary>
    private static Gen<LayoutRect> AnyRects { get; } = Gen.Select(
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        FuzzValues.Double,
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets a rectangle for the example tests.</summary>
    private static LayoutRect Example => new(Left, Top, Wide, High);

    /// <summary>Verifies that the right and bottom edges are the left and top edges plus the width and height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Edges_AreTheOriginPlusTheSize()
    {
        var rect = Example;

        using (Assert.Multiple())
        {
            await Assert.That(rect.Right).IsEqualTo(Left + Wide);
            await Assert.That(rect.Bottom).IsEqualTo(Top + High);
        }
    }

    /// <summary>Verifies that a point inside, or on the left or top edge, is contained.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Contains_PointInsideOrOnTheLeadingEdges_IsTrue()
    {
        var rect = Example;

        using (Assert.Multiple())
        {
            await Assert.That(rect.Contains(Left + Inside, Top + Inside)).IsTrue();
            await Assert.That(rect.Contains(Left, Top)).IsTrue();
            await Assert.That(rect.Contains(Left, Top + Inside)).IsTrue();
            await Assert.That(rect.Contains(Left + Inside, Top)).IsTrue();
        }
    }

    /// <summary>Verifies that a point on the right or bottom edge, or outside on any side, is not contained.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Contains_PointOnTheTrailingEdgesOrOutside_IsFalse()
    {
        var rect = Example;

        using (Assert.Multiple())
        {
            await Assert.That(rect.Contains(rect.Right, Top + Inside)).IsFalse();
            await Assert.That(rect.Contains(Left + Inside, rect.Bottom)).IsFalse();
            await Assert.That(rect.Contains(Left - Outside, Top + Inside)).IsFalse();
            await Assert.That(rect.Contains(Left + Inside, Top - Outside)).IsFalse();
            await Assert.That(rect.Contains(rect.Right + Outside, Top + Inside)).IsFalse();
            await Assert.That(rect.Contains(Left + Inside, rect.Bottom + Outside)).IsFalse();
        }
    }

    /// <summary>Verifies that rectangles that share area intersect, from either side.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersects_RectanglesThatOverlap_IsTrueBothWays()
    {
        var rect = Example;
        var other = new LayoutRect(Left + Overlap, Top + Overlap, Wide, High);

        using (Assert.Multiple())
        {
            await Assert.That(rect.Intersects(other)).IsTrue();
            await Assert.That(other.Intersects(rect)).IsTrue();
        }
    }

    /// <summary>Verifies that rectangles that only touch along an edge, or are apart on either axis, do not intersect.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersects_TouchingOrApart_IsFalse()
    {
        var rect = Example;
        var touchingRight = new LayoutRect(rect.Right, Top, Wide, High);
        var touchingBelow = new LayoutRect(Left, rect.Bottom, Wide, High);
        var apartAcross = new LayoutRect(rect.Right + Outside, Top, Wide, High);
        var apartDown = new LayoutRect(Left, rect.Bottom + Outside, Wide, High);
        var apartLeft = new LayoutRect(Left - Wide - Outside, Top, Wide, High);
        var apartUp = new LayoutRect(Left, Top - High - Outside, Wide, High);

        using (Assert.Multiple())
        {
            await Assert.That(rect.Intersects(touchingRight)).IsFalse();
            await Assert.That(rect.Intersects(touchingBelow)).IsFalse();
            await Assert.That(rect.Intersects(apartAcross)).IsFalse();
            await Assert.That(rect.Intersects(apartDown)).IsFalse();
            await Assert.That(rect.Intersects(apartLeft)).IsFalse();
            await Assert.That(rect.Intersects(apartUp)).IsFalse();
        }
    }

    /// <summary>
    /// Verifies that a rectangle with no width or no height shares no area with another, even where it lies strictly inside it, as the fuzz
    /// tests found: the shared area of the two has no area, so they do not intersect, from either side.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersects_ARectangleWithNoAreaInsideAnother_IsFalseBothWays()
    {
        var rect = Example;
        var noWidth = new LayoutRect(Left + Inside, Top + Inside, 0, Inside);
        var noHeight = new LayoutRect(Left + Inside, Top + Inside, Inside, 0);

        using (Assert.Multiple())
        {
            await Assert.That(rect.Intersects(noWidth)).IsFalse();
            await Assert.That(noWidth.Intersects(rect)).IsFalse();
            await Assert.That(rect.Intersects(noHeight)).IsFalse();
            await Assert.That(noHeight.Intersects(rect)).IsFalse();
        }
    }

    /// <summary>Verifies that the shared area of two overlapping rectangles is the rectangle between the later leading edges and the earlier trailing edges.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersect_RectanglesThatOverlap_IsTheSharedArea()
    {
        var rect = Example;
        var other = new LayoutRect(Left + Overlap, Top + Overlap, Wide, High);

        var shared = rect.Intersect(other);

        await Assert.That(shared).IsEqualTo(new(Left + Overlap, Top + Overlap, Wide - Overlap, High - Overlap));
    }

    /// <summary>Verifies that a rectangle inside another intersects as itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersect_RectangleInsideAnother_IsTheInnerRectangle()
    {
        var inner = new LayoutRect(Left + Inside, Top + Inside, Inside, Inside);

        await Assert.That(Example.Intersect(inner)).IsEqualTo(inner);
    }

    /// <summary>Verifies that rectangles that only touch share a line with no area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersect_RectanglesThatTouch_IsALineWithNoArea()
    {
        var rect = Example;
        var touching = new LayoutRect(rect.Right, Top, Wide, High);

        var shared = rect.Intersect(touching);

        using (Assert.Multiple())
        {
            await Assert.That(shared.Width).IsEqualTo(0);
            await Assert.That(shared.Height).IsEqualTo(High);
            await Assert.That(shared.X).IsEqualTo(rect.Right);
        }
    }

    /// <summary>Verifies that rectangles that are apart, on either axis, share an empty rectangle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intersect_RectanglesThatAreApart_IsEmpty()
    {
        var rect = Example;
        var apartAcross = new LayoutRect(rect.Right + Outside, Top, Wide, High);
        var apartDown = new LayoutRect(Left, rect.Bottom + Outside, Wide, High);

        using (Assert.Multiple())
        {
            await Assert.That(rect.Intersect(apartAcross)).IsEqualTo(default(LayoutRect));
            await Assert.That(rect.Intersect(apartDown)).IsEqualTo(default(LayoutRect));
        }
    }

    /// <summary>Verifies that growing moves each edge out by the distance for its axis, so each size grows by twice it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Inflate_MovesEveryEdgeOut()
    {
        var grown = Example.Inflate(Grow, GrowDown);

        await Assert.That(grown).IsEqualTo(new(Left - Grow, Top - GrowDown, Wide + (Grow * Sides), High + (GrowDown * Sides)));
    }

    /// <summary>Verifies that a negative distance shrinks the rectangle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Inflate_ANegativeDistance_Shrinks()
    {
        var shrunk = Example.Inflate(-Grow, -GrowDown);

        await Assert.That(shrunk).IsEqualTo(new(Left + Grow, Top + GrowDown, Wide - (Grow * Sides), High - (GrowDown * Sides)));
    }

    /// <summary>Verifies that two rectangles with the same numbers are equal and have the same hash code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_SameNumbers_IsEqual()
    {
        var same = new LayoutRect(Left, Top, Wide, High);

        using (Assert.Multiple())
        {
            await Assert.That(Example).IsEqualTo(same);
            await Assert.That(Example.GetHashCode()).IsEqualTo(same.GetHashCode());
            await Assert.That(Example).IsNotEqualTo(same with { Width = Wide + Outside });
        }
    }

    /// <summary>Verifies that the shared area is the same whichever rectangle asks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Intersect_AnyRectangles_IsTheSameFromEitherSide()
    {
        var checkedCases = 0;
        Gen.Select(Rects, Rects).Sample(
            (rect, other) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return rect.Intersect(other) == other.Intersect(rect);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that rectangles intersect exactly when their shared area has a width and a height, and that the area then lies inside both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Intersects_AnyRectangles_MatchesTheSharedArea()
    {
        var checkedCases = 0;
        Gen.Select(Rects, Rects).Sample(
            (rect, other) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var shared = rect.Intersect(other);
                return rect.Intersects(other)
                    ? other.Intersects(rect) && LiesInside(shared, rect) && LiesInside(shared, other) && shared.Width > 0 && shared.Height > 0
                    : !other.Intersects(rect) && shared.Width * shared.Height == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a point both rectangles contain is contained by their shared area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Intersect_AnyPointInBothRectangles_IsInTheSharedArea()
    {
        var checkedCases = 0;
        Gen.Select(Rects, Rects, Whole, Whole).Sample(
            (rect, other, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !(rect.Contains(x, y) && other.Contains(x, y)) || rect.Intersect(other).Contains(x, y);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that growing by a distance and then shrinking by it gives the rectangle back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Inflate_ThenShrinkingByTheSameDistance_GivesTheRectangleBack()
    {
        var checkedCases = 0;
        Gen.Select(Rects, Whole, Whole).Sample(
            (rect, horizontal, vertical) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return rect.Inflate(horizontal, vertical).Inflate(-horizontal, -vertical) == rect;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that no member throws for any numbers, including NaN, infinity and negative sizes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_NeverThrow()
    {
        var checkedCases = 0;
        Gen.Select(AnyRects, AnyRects, FuzzValues.Double, FuzzValues.Double).Sample(
            (rect, other, x, y) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                _ = rect.Right + rect.Bottom;
                _ = rect.Contains(x, y);
                _ = rect.Intersects(other);
                _ = rect.Intersect(other);
                _ = rect.Inflate(x, y);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Determines whether a rectangle lies inside another.</summary>
    /// <param name="inner">The rectangle that should be inside.</param>
    /// <param name="outer">The rectangle that should hold it.</param>
    /// <returns><see langword="true"/> when every edge of the inner rectangle is inside the outer one.</returns>
    private static bool LiesInside(in LayoutRect inner, in LayoutRect outer) =>
        inner.X >= outer.X
        && inner.Y >= outer.Y
        && inner.Right <= outer.Right
        && inner.Bottom <= outer.Bottom;
}
