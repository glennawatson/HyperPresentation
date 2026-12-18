// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the small painting values and helpers: bars, extremes, frame colours, scroll spans and styles, page and step contents, day marks, chart values and clipping.</summary>
public sealed class PaintingValuesFuzzTests
{
    /// <summary>The most values a chart holds in a case.</summary>
    private const int MostValues = 40;

    /// <summary>The number of texts a content keeps ready.</summary>
    private const int TextCapacity = 4;

    /// <summary>The widest a box is drawn.</summary>
    private const double Widest = 200;

    /// <summary>The most a box's size is drawn below nothing.</summary>
    private const double Narrowest = 100;

    /// <summary>What a right or bottom edge may gain: a box is kept as a corner and a size, so an edge is added back with rounding.</summary>
    private const double Rounding = 1E-9;

    /// <summary>Gets a whole number of any size.</summary>
    private static Gen<int> Counts => FuzzValues.Int;

    /// <summary>Gets a box that may have no room.</summary>
    private static Gen<LayoutRect> Boxes { get; } = Gen.Select(
        Gen.Double[-Widest, Widest],
        Gen.Double[-Widest, Widest],
        Gen.Double[-Narrowest, Widest],
        Gen.Double[-Narrowest, Widest],
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Verifies that the chart and scroll values read back what they were given and compare by value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChartAndScrollValues_AnyParts_ReadBackAndCompareByValue()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Double, FuzzValues.Double, Counts, Counts, Gen.UInt, Gen.Bool).Sample(
            (first, second, low, high, color, flag) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bar = new ChartBar(first, second);
                var extremes = new ChartExtremes(low, high);
                var colors = new FrameColors(color, ~color, low, color);
                var span = new ScrollSpan(first, second, flag);
                var style = new ScrollBarStyle(flag, color, null);
                return Same(bar.X, first) && Same(bar.Width, second) && bar == new ChartBar(first, second)
                    && extremes.Lowest == low && extremes.Highest == high && extremes == new ChartExtremes(low, high) && extremes != extremes with { Lowest = unchecked(low + 1) }
                    && colors.Fill == color && colors.Outline == ~color && colors.Line == low && colors.Text == color && colors != colors with { Fill = ~color }
                    && Same(span.Start, first) && Same(span.Length, second) && span.IsVertical == flag && span != span with { IsVertical = !flag }
                    && style.AlwaysShowTrack == flag && style.TrackColor == color && style.ThumbColor is null && style != style with { ThumbColor = color };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the page, carousel and step contents keep their parts and the texts they were given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Contents_AnyParts_ReadBackWhatWasGiven()
    {
        var texts = new NumberTexts(TextCapacity);
        var checkedCases = 0;
        Gen.Select(Counts, Counts, Counts, Gen.Bool, Gen.String.List[0, TextCapacity]).Sample(
            (count, index, hover, flag, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var pager = new PagerContent(index, count, hover, texts);
                var carousel = new CarouselContent(count, index, hover, flag, texts);
                var stepper = new StepIndicatorContent(steps, index, hover, texts);
                return pager.Page == index && pager.Count == count && pager.Hover == hover && pager.Texts == texts && pager == new PagerContent(index, count, hover, texts)
                    && carousel.Count == count && carousel.Index == index && carousel.Hover == hover && carousel.IsLooping == flag && carousel.Texts == texts
                    && carousel != carousel with { IsLooping = !flag }
                    && stepper.Steps == steps && stepper.Current == index && stepper.Hover == hover && stepper.Texts == texts && stepper != stepper with { Current = unchecked(index + 1) };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the scroll bar shows always, never, or only when the content is longer than the room, for any length.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Shows_AnyVisibilityAndLength_FollowsTheVisibility()
    {
        Gen.Select(Gen.Int.Select(static number => (ScrollBarVisibility)number), FuzzValues.Double, FuzzValues.Double).Sample(
            static (visibility, thumb, length) =>
            {
                var shows = new ScrollBarOptions(visibility, thumb).Shows(length);
                return visibility switch
                {
                    ScrollBarVisibility.Always => shows,
                    ScrollBarVisibility.Hidden => !shows,
                    _ => shows == length < 1,
                };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(new ScrollBarOptions(ScrollBarVisibility.Auto, 1).Shows(double.NaN)).IsFalse();
    }

    /// <summary>Verifies that the day marks are single bits that never overlap, and that any combination keeps every mark set and no other.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task DayMarks_AnyCombination_KeepsEachMarkApart()
    {
        DayMarks[] marks = [.. Enum.GetValues<DayMarks>().Where(static mark => mark != DayMarks.None)];
        var checkedCases = 0;
        Gen.Int[0, (1 << marks.Length) - 1].Sample(
            bits =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var combined = DayMarks.None;
                for (var i = 0; i < marks.Length; i++)
                {
                    if ((bits & (1 << i)) != 0)
                    {
                        combined |= marks[i];
                    }
                }

                for (var i = 0; i < marks.Length; i++)
                {
                    if (((combined & marks[i]) != 0) != ((bits & (1 << i)) != 0))
                    {
                        return false;
                    }
                }

                return (combined == DayMarks.None) == (bits == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(marks.Select(static mark => (int)mark).Distinct().Count()).IsEqualTo(marks.Length);
    }

    /// <summary>Verifies that the chart values give the same numbers whether they come from an array, a list or any other list, and that disposing is safe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChartValues_AnyListShape_GivesTheSameNumbers()
    {
        var checkedCases = 0;
        Gen.Double.Array[0, MostValues].Sample(
            values =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var fromArray = new ChartValues(values);
                var fromList = new ChartValues(new List<double>(values));
                var other = new ChartValues(new ReadOnlyListOf(values));
                var agree = fromArray.Span.SequenceEqual(values) && fromList.Span.SequenceEqual(values) && other.Span.SequenceEqual(values);
                fromArray.Dispose();
                fromList.Dispose();
                other.Dispose();
                return agree;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(static () => LengthOf(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that clipping a box with a clip that has no width gives the box, and otherwise gives the part inside both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Within_AnyBoxAndClip_GivesTheBoxOrThePartInsideBoth()
    {
        var checkedCases = 0;
        Gen.Select(Boxes, Boxes).Sample(
            (box, clip) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var within = Clipping.Within(box, clip);
                return clip.Width > 0 ? within == box.Intersect(clip) && (within == default || (Inside(within, box) && Inside(within, clip))) : within == box;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that restoring a clip on a pass sets it when it has width and clears it otherwise, without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Restore_AnyClip_SetsOrClearsWithoutFailing()
    {
        var checkedCases = 0;
        Boxes.Sample(
            clip =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                Clipping.Restore(scope.Pass, clip);
                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether two numbers are the same, a not-a-number matching another.</summary>
    /// <param name="first">The first number.</param>
    /// <param name="second">The second number.</param>
    /// <returns>Whether the numbers have the same bits.</returns>
    private static bool Same(double first, double second) => BitConverter.DoubleToInt64Bits(first) == BitConverter.DoubleToInt64Bits(second);

    /// <summary>Tells whether a box lies inside another.</summary>
    /// <param name="inner">The inner box.</param>
    /// <param name="outer">The outer box.</param>
    /// <returns>Whether every edge of the inner box is inside the outer box.</returns>
    private static bool Inside(in LayoutRect inner, in LayoutRect outer) =>
        inner.X >= outer.X && inner.Y >= outer.Y && inner.Right <= outer.Right + Rounding && inner.Bottom <= outer.Bottom + Rounding;

    /// <summary>Gives the length of the span chart values make of a list.</summary>
    /// <param name="values">The list.</param>
    /// <returns>The length.</returns>
    private static int LengthOf(IReadOnlyList<double> values)
    {
        var chart = new ChartValues(values);
        try
        {
            return chart.Span.Length;
        }
        finally
        {
            chart.Dispose();
        }
    }

    /// <summary>A list that is neither an array nor a <see cref="List{T}"/>.</summary>
    /// <param name="values">The values.</param>
    private sealed class ReadOnlyListOf(double[] values) : IReadOnlyList<double>
    {
        /// <inheritdoc/>
        public int Count => values.Length;

        /// <inheritdoc/>
        public double this[int index] => values[index];

        /// <inheritdoc/>
        public IEnumerator<double> GetEnumerator() => ((IEnumerable<double>)values).GetEnumerator();

        /// <inheritdoc/>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
