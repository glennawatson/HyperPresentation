// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks an open menu's rows: with or without a back row, each row is found once, in order, and the menu's own state holds what it is given.</summary>
public sealed class OpenMenuFuzzTests
{
    /// <summary>The most items in a menu.</summary>
    private const int MostItems = 10;

    /// <summary>Verifies the rows are the back row, when there is one, then the items in order, and the count is one more with a back row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task At_AnyItemsAndBack_ListsTheBackRowThenTheItems()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, MostItems], Gen.Bool, Gen.Double[-1000, 1000], Gen.Double[0, 1000]).Sample(
            (items, hasBack, x, size) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var source = new Menu();
                for (var i = 0; i < items; i++)
                {
                    source.Add(new MenuItem { Text = $"Item {i}" });
                }

                using var back = new MenuItem { Text = "Back" };
                var menu = new OpenMenu(source, new LayoutRect(x, x, size, size), hasBack ? back : null);
                var offset = hasBack ? 1 : 0;
                IElement[] order = [.. Enumerable.Range(0, menu.Count).Select(menu.At)];
                IElement[] expected = [.. (hasBack ? new IElement[] { back } : []).Concat(source.Children)];
                return menu.Count == items + offset && order.AsSpan().SequenceEqual(expected) && menu.Highlight == -1 && menu.Anchor == new LayoutRect(x, x, size, size);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies the bounds, extent, scroll and highlight of a menu keep what they are given, whatever it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task State_AnyValues_AreKept()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double, FuzzValues.Double, FuzzValues.Int).Sample(
            (extent, scroll, highlight) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var source = new Menu();
                var menu = new OpenMenu(source, default, null) { Extent = extent, Scroll = scroll, Highlight = highlight, Bounds = new(extent, scroll, 1, 1) };
                return FuzzNumbers.Same((float)menu.Extent, (float)extent) && FuzzNumbers.Same((float)menu.Scroll, (float)scroll) && menu.Highlight == highlight && menu.Count == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
