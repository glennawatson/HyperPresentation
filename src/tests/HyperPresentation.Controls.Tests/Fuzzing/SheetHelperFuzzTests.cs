// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Makes areas from pairs of points and finds the newest cached entry, with anything on or off a list and a sheet.</summary>
public sealed class SheetHelperFuzzTests
{
    /// <summary>The largest coordinate generated.</summary>
    private const int Far = 100;

    /// <summary>Gets a point, on a sheet or off them all.</summary>
    private static Gen<SheetPoint> Points { get; } = Gen.Select(Gen.Int[-1, 1], Gen.Int[0, Far], Gen.Int[0, Far], static (sheet, x, y) => new SheetPoint(sheet, x, y));

    /// <summary>Verifies an area between two points on one sheet covers both, and any other pair gives no usable area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPoints_GiveTheAreaBetweenThem()
    {
        var checkedCases = 0;
        Gen.Select(Points, Points).Sample(
            (start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var area = SheetArea.Between(start, end);
                var between = new SheetArea(start.Sheet, Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
                return !start.IsOnSheet || start.Sheet != end.Sheet ? !area.IsUsable : area == between;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a node is given back only while it is still in a list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNode_IsGivenBackOnlyWhileListed()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Bool, Gen.Bool).Sample(
            (value, given, removed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var list = new LinkedList<int>();
                var node = list.AddFirst(value);
                if (removed)
                {
                    list.Remove(node);
                }

                return TileCache.StillListed(given ? node : null) == (given && !removed ? node : null);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
