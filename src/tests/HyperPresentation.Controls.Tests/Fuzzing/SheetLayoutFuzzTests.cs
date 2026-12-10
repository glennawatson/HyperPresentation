// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks sheet layouts of any sizes, arrangements, scales, gaps and margins: the sheets never overlap and stay in the extent
/// in reading order, a hit test finds what a search of every sheet finds, and the visible range never leaves out a sheet in view.
/// </summary>
public sealed class SheetLayoutFuzzTests
{
    /// <summary>The most sheets.</summary>
    private const int MostSheets = 24;

    /// <summary>The largest side of a sheet in its units.</summary>
    private const float LargestSide = 900;

    /// <summary>The smallest and largest scales.</summary>
    private const float SmallestScale = 0.05F;

    /// <summary>The largest scale.</summary>
    private const float LargestScale = 3;

    /// <summary>The largest gap and margin.</summary>
    private const double LargestGap = 40;

    /// <summary>The widest viewport.</summary>
    private const double WidestViewport = 4000;

    /// <summary>The points checked in each layout.</summary>
    private const int Points = 12;

    /// <summary>A half.</summary>
    private const double Half = 0.5;

    /// <summary>Gets a laid out sheet set with points to check it at.</summary>
    private static Gen<Laid> Layouts { get; } =
        from sizes in Gen.Select(Gen.Float[1, LargestSide], Gen.Float[1, LargestSide], static (width, height) => new SheetSize(width, height)).Array[0, MostSheets]
        from arrangement in Gen.Enum<SheetArrangement>()
        from scale in Gen.Float[SmallestScale, LargestScale]
        from spacing in Gen.Frequency((FuzzCounts.Rare, Gen.Const(0D)), (FuzzCounts.Common, Gen.Double[0, LargestGap]))
        from margin in Gen.Double[0, LargestGap]
        from viewport in Gen.Double[0, WidestViewport]
        from points in Gen.Select(Gen.Double.Unit, Gen.Double.Unit, Gen.Double.Unit, Gen.Double.Unit).Array[Points]
        select Lay(sizes, new(arrangement, scale, spacing, margin, viewport), points);

    /// <summary>Verifies that the sheets do not overlap, stay inside the extent, and come in reading order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Arrange_PlacesSheetsApartInsideTheExtentInOrder()
    {
        var checkedCases = 0;
        Layouts.Sample(
            laid =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var layout = laid.Layout;
                var boxes = Enumerable.Range(0, layout.Count).Select(layout.BoundsOf).ToArray();
                var inside = Array.TrueForAll(boxes, box => box.X >= 0 && box.Y >= 0 && box.Right <= layout.ExtentWidth && box.Bottom <= layout.ExtentHeight);
                var apart = boxes.Select((box, index) => boxes.Skip(index + 1).All(other => !box.Intersects(other))).All(static ok => ok);

                // In reading order each sheet is to the right of the one before it in its row, or wholly below it in a later row.
                var ordered = boxes.Zip(boxes.Skip(1)).All(static pair => pair.Second.X >= pair.First.Right || pair.Second.Y >= pair.First.Bottom);
                return layout.Count == laid.Sizes.Length && inside && apart && ordered;
            },
            iter: FuzzCounts.CostlyIterations,
            print: Describe);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a hit test finds the sheet that a search of every sheet finds, and the nearest sheet to a sheet's middle is that sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTestAndNearest_MatchASearchOfEverySheet()
    {
        var checkedCases = 0;
        Layouts.Sample(
            laid =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var layout = laid.Layout;
                var hits = Array.TrueForAll(laid.Points, point =>
                {
                    var (x, y) = (point.A * layout.ExtentWidth, point.B * layout.ExtentHeight);
                    var found = Enumerable.Range(0, layout.Count).FirstOrDefault(index => layout.BoundsOf(index).Contains(x, y), -1);
                    return layout.HitTest(x, y) == found;
                });
                var middles = Enumerable.Range(0, layout.Count).All(index =>
                {
                    var box = layout.BoundsOf(index);
                    var (x, y) = (box.X + (box.Width * Half), box.Y + (box.Height * Half));
                    return layout.HitTest(x, y) == index && layout.NearestTo(x, y) == index;
                });
                return hits && middles && (layout.Count > 0 || layout.NearestTo(0, 0) == -1);
            },
            iter: FuzzCounts.CostlyIterations,
            print: Describe);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the range of sheets in a band or an area holds every sheet that shares any of it, and only real sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BetweenAndWithin_HoldEverySheetInView()
    {
        var checkedCases = 0;
        Layouts.Sample(
            laid =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var layout = laid.Layout;
                return Array.TrueForAll(laid.Points, point =>
                {
                    var (left, right) = Ordered(point.A * layout.ExtentWidth, point.C * layout.ExtentWidth);
                    var (top, bottom) = Ordered(point.B * layout.ExtentHeight, point.D * layout.ExtentHeight);
                    var area = new LayoutRect(left, top, right - left, bottom - top);
                    layout.Between(top, bottom, out var bandFirst, out var bandLast);
                    layout.Within(area, out var areaFirst, out var areaLast);
                    return Enumerable.Range(0, layout.Count).All(index =>
                    {
                        var box = layout.BoundsOf(index);
                        var inBand = box.Y < bottom && box.Bottom > top;
                        var inArea = inBand && box.X < right && box.Right > left;
                        return (!inBand || (bandFirst <= index && index <= bandLast)) && (!inArea || (areaFirst <= index && index <= areaLast));
                    }) && Real(layout, bandFirst, bandLast) && Real(layout, areaFirst, areaLast);
                });
            },
            iter: FuzzCounts.CostlyIterations,
            print: Describe);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Lays out sheets of the given sizes.</summary>
    /// <param name="sizes">The sheet sizes.</param>
    /// <param name="options">How to lay them out.</param>
    /// <param name="points">Points to check the layout at, each part from 0 to 1 of the extent.</param>
    /// <returns>The layout.</returns>
    private static Laid Lay(SheetSize[] sizes, in SheetLayoutOptions options, (double A, double B, double C, double D)[] points)
    {
        var source = new SizedSource(sizes);
        var layout = new SheetLayout();
        layout.Measure(source, options.Arrangement);
        layout.Arrange(source, options);
        return new(sizes, options, layout, points);
    }

    /// <summary>Describes a layout for a failure message: its options and the sizes of its sheets.</summary>
    /// <param name="laid">The layout.</param>
    /// <returns>The description.</returns>
    private static string Describe(Laid laid) => $"{laid.Options} sheets [{string.Join(", ", laid.Sizes)}]";

    /// <summary>Puts two numbers in order.</summary>
    /// <param name="first">One number.</param>
    /// <param name="second">The other.</param>
    /// <returns>The smaller, then the larger.</returns>
    private static (double Low, double High) Ordered(double first, double second) => first <= second ? (first, second) : (second, first);

    /// <summary>Tells whether a range is empty or names only real sheets.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="first">The first sheet.</param>
    /// <param name="last">The last sheet.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool Real(SheetLayout layout, int first, int last) => last < first || (first >= 0 && last < layout.Count);

    /// <summary>A document whose sheets have the given sizes.</summary>
    /// <param name="sizes">The sheet sizes.</param>
    private sealed class SizedSource(SheetSize[] sizes) : ISheetSource
    {
        /// <inheritdoc/>
        public int Id => 1;

        /// <inheritdoc/>
        public int SheetCount => sizes.Length;

        /// <inheritdoc/>
        public bool IsDisposed => false;

        /// <inheritdoc/>
        public SheetSize SizeOf(int sheet) => sizes[sheet];

        /// <inheritdoc/>
        public bool Render(in SheetRender render, RenderTarget target) => false;
    }

    /// <summary>A layout and the points to check it at.</summary>
    /// <param name="Sizes">The sheet sizes.</param>
    /// <param name="Options">How they were laid out.</param>
    /// <param name="Layout">The arranged layout.</param>
    /// <param name="Points">The points.</param>
    private sealed record Laid(SheetSize[] Sizes, SheetLayoutOptions Options, SheetLayout Layout, (double A, double B, double C, double D)[] Points);
}
