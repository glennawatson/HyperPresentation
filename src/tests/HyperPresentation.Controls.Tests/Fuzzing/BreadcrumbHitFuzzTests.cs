// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="BreadcrumbPainter.CrumbAt"/> against the boxes <see cref="BreadcrumbPainter.CrumbBounds"/> gives.</summary>
public sealed class BreadcrumbHitFuzzTests
{
    /// <summary>The most places in a trail.</summary>
    private const int MostPlaces = 6;

    /// <summary>The farthest a point is drawn from the trail's left edge, to either side.</summary>
    private const double Reach = 400;

    /// <summary>The width of the trail's left edge area the points are drawn around.</summary>
    private const double HalfPixel = 0.5;

    /// <summary>Verifies that a point inside a place's box hits that place, and a point left of the trail, in a gap or past the end hits none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CrumbAt_AnyPoint_HitsThePlaceWhoseBoxHoldsIt()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String[0, MostPlaces].List[0, MostPlaces], Gen.Double[-Reach, Reach], Gen.Double[-Reach, Reach]).Sample(
            (names, left, x) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var bounds = new LayoutRect(left, 0, Reach, 1);
                var items = names;
                var expected = -1;
                for (var i = 0; i < items.Count && expected < 0; i++)
                {
                    var box = BreadcrumbPainter.CrumbBounds(look, bounds, items, i);
                    expected = x >= box.X && x < box.X + box.Width ? i : -1;
                }

                return BreadcrumbPainter.CrumbAt(look, bounds, items, x) == expected;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a point left of the first place, and a point of the middle of each place, give none and that place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CrumbAt_LeftOfTheTrailAndMiddleOfEachPlace_GivesNoneAndThePlace()
    {
        var checkedCases = 0;
        Gen.Select(Gen.String[1, MostPlaces].List[1, MostPlaces], Gen.Double[-Reach, Reach]).Sample(
            (names, left) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var bounds = new LayoutRect(left, 0, Reach, 1);
                var items = names;
                var middles = true;
                for (var i = 0; i < items.Count; i++)
                {
                    var box = BreadcrumbPainter.CrumbBounds(look, bounds, items, i);
                    middles &= box.Width <= 0 || BreadcrumbPainter.CrumbAt(look, bounds, items, box.X + (box.Width * HalfPixel)) == i;
                }

                return middles && BreadcrumbPainter.CrumbAt(look, bounds, items, left - HalfPixel) == -1;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }
}
