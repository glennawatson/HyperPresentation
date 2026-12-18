// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list scrolls by screens, as Space and Page Down do in a reader.</summary>
public sealed class BlockListScreenScrollTests
{
    /// <summary>The blocks of a long list.</summary>
    private const int Long = 200;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>The most scrolls of one fuzzed run.</summary>
    private const int MostScrolls = 8;

    /// <summary>The most screens of one fuzzed scroll.</summary>
    private const double MostScreens = 3;

    /// <summary>How far apart two places can be and still be the same.</summary>
    private const double Tolerance = 0.5;

    /// <summary>Verifies a screen down moves the view by the height of the view, and a screen back returns it, signalling each.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OneScreen_MovesTheViewByItsHeight()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var moves = new List<int>();
        using var watch = fixture.List.FirstVisibleChanged.SubscribeSafe(moves.Add);
        var height = fixture.Pane.Scroll.Viewport.Height;

        fixture.List.ScrollByScreens(1);
        fixture.Settle();
        var down = fixture.Pane.Scroll.Y;
        fixture.List.ScrollByScreens(-1);
        fixture.Settle();

        await Assert.That(down).IsEqualTo(height).Within(Tolerance);
        await Assert.That(fixture.Pane.Scroll.Y).IsEqualTo(0).Within(Tolerance);
        await Assert.That(moves).IsNotEmpty();
    }

    /// <summary>Verifies scrolling stops at the ends, and a number that is not a distance is ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scrolling_StopsAtTheEnds()
    {
        using var fixture = new BlockListFixture(Long, Group);

        fixture.List.ScrollByScreens(-MostScreens);
        fixture.Settle();
        var top = fixture.Pane.Scroll.Y;
        fixture.List.ScrollByScreens(double.NaN);
        fixture.List.ScrollByScreens(double.PositiveInfinity);
        fixture.Settle();
        fixture.List.ScrollByScreens(Long);
        fixture.Settle();
        var bottom = fixture.Pane.Scroll.Y;
        var farthest = fixture.Pane.Scroll.Extent.Height - fixture.Pane.Scroll.Viewport.Height;

        await Assert.That(top).IsEqualTo(0).Within(Tolerance);
        await Assert.That(bottom).IsEqualTo(farthest).Within(Tolerance);
        await Assert.That(static () => Blocks.BlockListScroll.ScrollByScreens(null!, 1)).Throws<ArgumentNullException>();
    }

    /// <summary>Fuzzes scrolls in any order: the view stays between the first and last block.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyScrolls_StayInsideTheList() =>
        Gen.Double[-MostScreens, MostScreens].Array[0, MostScrolls].Sample(
            static screens =>
            {
                using var fixture = new BlockListFixture(Long, Group);
                foreach (var by in screens)
                {
                    fixture.List.ScrollByScreens(by);
                    fixture.Settle();
                }

                var scroll = fixture.Pane.Scroll;
                return scroll.Y >= -Tolerance && scroll.Y <= scroll.Extent.Height - scroll.Viewport.Height + Tolerance;
            },
            iter: FuzzCounts.CostlyIterations);
}
