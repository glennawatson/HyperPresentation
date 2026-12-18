// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that the cached read-out of a chart point always matches a fresh write, whatever happened to the chart since, and is reused when nothing did.</summary>
public sealed class ReadingCacheFuzzTests
{
    /// <summary>The room a fresh write gets, which holds any read-out the tests build.</summary>
    private const int FreshRoom = 4096;

    /// <summary>Gets two sets of series and the points to read after each.</summary>
    private static Gen<ReadingCase> Cases { get; } = Gen.Select(
        ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries],
        ChartInputs.SeriesOf.Array[0, ChartInputs.MostSeries],
        ChartInputs.Points,
        ChartInputs.Points,
        static (first, second, point, other) => new ReadingCase(first, second, point, other));

    /// <summary>Verifies that the text and the characters match a fresh write before and after the chart's data changes, and after the cache is reset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Text_AfterAnyChange_MatchesAFreshWrite()
    {
        var checkedCases = 0;
        Cases.Sample(
            readingCase =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var chart = new Chart { Series = readingCase.First };
                var cache = new ReadingCache();
                var before = cache.Text(chart, readingCase.Point) == Fresh(chart, readingCase.Point)
                    && cache.Characters(chart, readingCase.Point).SequenceEqual(Fresh(chart, readingCase.Point));
                chart.Series = readingCase.Second;
                var after = cache.Text(chart, readingCase.Point) == Fresh(chart, readingCase.Point)
                    && cache.Text(chart, readingCase.Other) == Fresh(chart, readingCase.Other);
                cache.Reset();
                return before && after && cache.Text(chart, readingCase.Other) == Fresh(chart, readingCase.Other);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that asking again for the same point of an unchanged chart gives the very same string, and that a reset makes a new one with the same words.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Text_AskedAgainWithNothingChanged_IsTheSameString()
    {
        var checkedCases = 0;
        Cases.Sample(
            readingCase =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var chart = new Chart { Series = readingCase.First };
                var cache = new ReadingCache();
                var first = cache.Text(chart, readingCase.Point);
                var again = cache.Text(chart, readingCase.Point);
                cache.Reset();
                return ReferenceEquals(first, again) && cache.Text(chart, readingCase.Point) == first;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Writes a point the plain way, into more room than any read-out needs.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The point.</param>
    /// <returns>The text.</returns>
    private static string Fresh(Chart chart, ChartPoint point)
    {
        var room = new char[FreshRoom];
        _ = ChartText.TryWrite(chart, point, room, out var written);
        return new(room, 0, written);
    }

    /// <summary>A chart's series before and after a change, and two points to read.</summary>
    /// <param name="First">The series to start with.</param>
    /// <param name="Second">The series after the change.</param>
    /// <param name="Point">The point read before and after.</param>
    /// <param name="Other">A point read after.</param>
    private sealed record ReadingCase(ChartSeries[] First, ChartSeries[] Second, ChartPoint Point, ChartPoint Other);
}
