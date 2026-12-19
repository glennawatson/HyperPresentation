// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the flow that wraps children onto new rows, against a plain version, and which panels wrap.</summary>
public sealed class ElementFlowsFuzzTests
{
    /// <summary>The most children in a panel.</summary>
    private const int MostChildren = 10;

    /// <summary>The largest size of a child or an area.</summary>
    private const double MostSize = 200;

    /// <summary>The halves of a row, whose middle a child is centred on.</summary>
    private const double Halves = 2;

    /// <summary>The side of the window.</summary>
    private const int Side = 100;

    /// <summary>Gets the way a child is: how big it asks to be and whether it shows.</summary>
    private static Gen<FlowChild> Children { get; } = Gen.Select(
        Gen.Double[0, MostSize],
        Gen.Double[0, MostSize],
        Gen.Frequency((FuzzCounts.Common, Gen.Const(true)), (FuzzCounts.Rare, Gen.Const(false))),
        static (width, height, shown) => new FlowChild(width, height, shown));

    /// <summary>Verifies that children flow onto rows no wider than the area, that the height returned is the rows' height, and that arranged children sit where the plain version puts them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Flow_AnyChildrenAndArea_MatchesThePlainVersion()
    {
        var checkedCases = 0;
        Gen.Select(Children.Array[0, MostChildren], Gen.Double[-MostSize, MostSize], Gen.Double[-MostSize, MostSize], Gen.Double[0, MostSize], Gen.Bool).Sample(
            (children, left, top, width, arrange) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var panel = new WrapPanel();
                foreach (var child in children)
                {
                    var spacer = new Spacer { IsVisible = child.Shown };
                    spacer.ElementState.Desired = new(child.Width, child.Height);
                    panel.Add(spacer);
                }

                using var driver = new ElementDriver(panel, Side, Side);
                var look = driver.Host.Look;
                var spacing = ElementLayout.SpacingOf(look, panel);
                var area = new LayoutRect(left, top, width, MostSize);
                var expected = Plain(children, area, spacing);
                for (var i = 0; i < children.Length; i++)
                {
                    panel.Children[i].ElementState.Desired = new(children[i].Width, children[i].Height);
                }

                var height = ElementFlows.Flow(look, panel, area, arrange);
                return FuzzNumbers.Near(height, expected.Height) && (!arrange || Matches(panel, expected.Places));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies only wrap panels, and tool bars and menu bars set to wrap, are wrapped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Wraps_AnyPanel_IsTrueOnlyForWrappingOnes()
    {
        var checkedCases = 0;
        Gen.Bool.Sample(
            wrap =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var toolBar = new ToolBar { Wrap = wrap };
                using var menuBar = new MenuBar { Wrap = wrap };
                using var column = new Column();
                using var wrapPanel = new WrapPanel();
                return ElementFlows.Wraps(toolBar) == wrap && ElementFlows.Wraps(menuBar) == wrap && ElementFlows.Wraps(wrapPanel) && !ElementFlows.Wraps(column);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Lays children out the plain way: one at a time, on a new row when the next does not fit, each centred down its row.</summary>
    /// <param name="children">The children.</param>
    /// <param name="area">The area.</param>
    /// <param name="spacing">The gap between children and rows.</param>
    /// <returns>The height and each shown child's place.</returns>
    private static FlowResult Plain(FlowChild[] children, in LayoutRect area, double spacing)
    {
        var places = new List<LayoutRect?>();
        var used = 0.0;
        var y = area.Y;
        var rowHeight = 0.0;
        var rowStart = 0;
        foreach (var child in children)
        {
            if (!child.Shown)
            {
                places.Add(null);
                continue;
            }

            var width = Math.Min(child.Width, area.Width);

            // A row that holds nothing yet, or only children with no width, starts at the left edge.
            if (used > 0 && used + spacing + width > area.Width)
            {
                Centre(places, rowStart, rowHeight);
                rowStart = places.Count;
                used = 0;
                y += rowHeight + spacing;
                rowHeight = 0;
            }

            used += used > 0 ? spacing : 0;
            places.Add(new(area.X + used, y, width, child.Height));
            used += width;
            rowHeight = Math.Max(rowHeight, child.Height);
        }

        Centre(places, rowStart, rowHeight);
        return new(y - area.Y + rowHeight, places);
    }

    /// <summary>Moves the children of a row down to its middle, by whole pixels.</summary>
    /// <param name="places">The places so far.</param>
    /// <param name="start">The row's first child.</param>
    /// <param name="height">The row's height.</param>
    private static void Centre(List<LayoutRect?> places, int start, double height)
    {
        for (var i = start; i < places.Count; i++)
        {
            places[i] = places[i] is { } place ? place with { Y = place.Y + Math.Round((height - place.Height) / Halves) } : null;
        }
    }

    /// <summary>Checks the children of a panel sit where the plain version put them, and hidden ones have no place.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="places">Where each child should be, or none for a hidden one.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Matches(WrapPanel panel, List<LayoutRect?> places)
    {
        for (var i = 0; i < places.Count; i++)
        {
            var bounds = panel.Children[i].Bounds;
            var expected = places[i];
            var same = expected is { } place
                ? FuzzNumbers.Near(bounds.X, place.X) && FuzzNumbers.Near(bounds.Y, place.Y) && FuzzNumbers.Near(bounds.Width, place.Width) && FuzzNumbers.Near(bounds.Height, place.Height)
                : bounds == default;
            if (!same)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A child of the flow.</summary>
    /// <param name="Width">The width it asks for.</param>
    /// <param name="Height">The height it asks for.</param>
    /// <param name="Shown">Whether it shows.</param>
    private sealed record FlowChild(double Width, double Height, bool Shown);

    /// <summary>The outcome of the plain flow.</summary>
    /// <param name="Height">The height of the rows.</param>
    /// <param name="Places">Where each child goes, or none for a hidden one.</param>
    private sealed record FlowResult(double Height, List<LayoutRect?> Places);
}
