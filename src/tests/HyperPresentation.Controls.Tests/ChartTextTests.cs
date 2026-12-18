// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the words a screen reader hears about a chart and a sparkline.</summary>
public sealed class ChartTextTests
{
    /// <summary>How many series the examples have, one more than a summary names.</summary>
    private const int ManySeries = 10;

    /// <summary>The index of a place that holds no value.</summary>
    private const int Empty = 2;

    /// <summary>A series' name.</summary>
    private const string North = "North";

    /// <summary>Another series' name.</summary>
    private const string South = "South";

    /// <summary>The room a read-out is written into.</summary>
    private const int RoomLength = 64;

    /// <summary>The length of a series name longer than the read-out buffer's first room.</summary>
    private const int LongName = 300;

    /// <summary>The words of a sparkline.</summary>
    private const string Words = "Visitors";

    /// <summary>A value of three.</summary>
    private const double Three = 3;

    /// <summary>A value of five.</summary>
    private const double Five = 5;

    /// <summary>A value of six.</summary>
    private const double Six = 6;

    /// <summary>A value of nine.</summary>
    private const double Nine = 9;

    /// <summary>A value of twelve.</summary>
    private const double Twelve = 12;

    /// <summary>A value of twenty.</summary>
    private const double Twenty = 20;

    /// <summary>A value of thirty.</summary>
    private const double Thirty = 30;

    /// <summary>Checks a chart's summary names its title, kind, size and the span of each series.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Summary_NamesTitleKindSizeAndSpans()
    {
        using var chart = new Chart { Title = "Sales", Kind = ChartKind.Bar, Series = [new(North, [Three, Nine, Six]), new(South, [double.NaN])] };

        await Assert.That(chart.Summary).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"Sales: bar chart, 2 series, 3 values. North: {Three} to {Nine}. South: no values."));
    }

    /// <summary>Checks a chart with no title or data still reads sensibly, and every kind has its word.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Summary_WithoutTitleOrData_StillReads()
    {
        using var line = new Chart();
        using var area = new Chart { Kind = ChartKind.Area };

        await Assert.That(line.Summary).IsEqualTo("line chart, 0 series, 0 values.");
        await Assert.That(area.Summary).IsEqualTo("area chart, 0 series, 0 values.");
    }

    /// <summary>Checks a summary names only the first series and leaves out the rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Summary_NamesOnlyTheFirstSeries()
    {
        using var chart = new Chart { Series = [.. Enumerable.Range(0, ManySeries).Select(static i => new ChartSeries(string.Create(CultureInfo.InvariantCulture, $"S{i}"), [i]))] };

        await Assert.That(chart.Summary).Contains("S7");
        await Assert.That(chart.Summary).DoesNotContain("S8");
        await Assert.That(chart.Summary).Contains("10 series");
    }

    /// <summary>Checks a point's read-out gives its series, its label or place, and its value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reading_GivesSeriesPlaceAndValue()
    {
        using var chart = new Chart { Labels = ["Jan", "Feb"], Series = [new(North, [Three, Nine, double.NaN])] };

        await Assert.That(Written(chart, new(0, 1))).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"North, Feb: {Nine}"));
        await Assert.That(Written(chart, new(0, Empty))).IsEqualTo("North, 3: no value");
        await Assert.That(Written(chart, new(1, 0))).IsEmpty();
        await Assert.That(Written(chart, ChartPoint.None)).IsEmpty();
    }

    /// <summary>Checks a read-out that does not fit says so at every length, and a room of its exact size holds it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryWrite_TooSmall_SaysSoAtEveryLength()
    {
        using var chart = new Chart { Labels = ["Jan", "Feb"], Series = [new(North, [Three, double.NaN])] };
        var number = Written(chart, new(0, 0));
        var empty = Written(chart, new(0, 1));
        var tooSmall = true;
        for (var room = 0; room < number.Length; room++)
        {
            tooSmall &= !ChartText.TryWrite(chart, new(0, 0), new char[room], out _);
        }

        for (var room = 0; room < empty.Length; room++)
        {
            tooSmall &= !ChartText.TryWrite(chart, new(0, 1), new char[room], out _);
        }

        await Assert.That(tooSmall).IsTrue();
        await Assert.That(ChartText.TryWrite(chart, new(0, 0), new char[number.Length], out var written)).IsTrue();
        await Assert.That(written).IsEqualTo(number.Length);
    }

    /// <summary>Checks a chart's summary and read-outs use the words the chart is given, so a host can translate them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Words_AreTheChartsOwn()
    {
        using var chart = new Chart
        {
            Title = "Ventes",
            Kind = ChartKind.Area,
            AreaText = "graphique en aires",
            LineText = "courbe",
            BarText = "barres",
            SeriesText = "series",
            ValuesText = "valeurs",
            NoValuesText = "aucune valeur",
            NoValueText = "sans valeur",
            ToText = "a",
            Series = [new("Nord", [Three, Nine, double.NaN]), new("Sud", [double.NaN])],
        };

        await Assert.That(chart.Summary).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"Ventes: graphique en aires, 2 series, 3 valeurs. Nord: {Three} a {Nine}. Sud: aucune valeur."));
        await Assert.That(Written(chart, new(0, Empty))).IsEqualTo("Nord, 3: sans valeur");

        chart.Kind = ChartKind.Line;
        await Assert.That(chart.Summary).Contains("courbe");
        chart.Kind = ChartKind.Bar;
        await Assert.That(chart.Summary).Contains("barres");
    }

    /// <summary>Checks changing a word makes the summary and the read-out new without changing the data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Words_WhenChanged_RewriteTheSummaryAndReadOut()
    {
        using var chart = new Chart { Series = [new(North, [Three, double.NaN])] };
        var before = chart.Summary;
        var text = chart.LitReading.Text(chart, new(0, 1));
        var version = chart.Version;

        chart.NoValueText = "none";
        chart.SeriesText = "rows";
        chart.SeriesText = "rows";

        await Assert.That(chart.Summary).IsNotEqualTo(before);
        await Assert.That(chart.Summary).Contains("rows");
        await Assert.That(chart.LitReading.Text(chart, new(0, 1))).IsNotEqualTo(text).And.EndsWith("none");
        await Assert.That(chart.Version).IsEqualTo(version);
    }

    /// <summary>Checks the read-out cache gives the same text until the point or the data changes, as characters and as a string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadingCache_KeepsTheReadOutUntilItChanges()
    {
        using var chart = new Chart { Series = [new(North, [Three, Nine])] };
        var cache = new ReadingCache();

        var first = cache.Characters(chart, new(0, 0)).ToString();
        var text = cache.Text(chart, new(0, 0));
        var again = cache.Text(chart, new(0, 0));
        var other = cache.Text(chart, new(0, 1));
        chart.Series = [new(South, [Nine])];
        var after = cache.Text(chart, new(0, 0));

        await Assert.That(text).IsEqualTo(first);
        await Assert.That(again).IsSameReferenceAs(text);
        await Assert.That(other).IsNotEqualTo(text);
        await Assert.That(after).StartsWith(South);
        await Assert.That(cache.Characters(chart, ChartPoint.None).IsEmpty).IsTrue();
    }

    /// <summary>Checks a read-out longer than the buffer's first room grows the buffer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadingCache_LongReadOut_GrowsTheBuffer()
    {
        var name = new string('n', LongName);
        using var chart = new Chart { Series = [new(name, [Three])] };

        var text = new ReadingCache().Text(chart, new(0, 0));

        await Assert.That(text).StartsWith(name);
    }

    /// <summary>Checks a sparkline's summary gives the span and which way the values went, with its words first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trend_GivesSpanAndDirection()
    {
        using var rising = new Sparkline { Values = [Twelve, Thirty, Twenty, Thirty] };
        using var falling = new Sparkline { Text = Words, Values = [Thirty, Twelve, Twenty, Twelve] };
        using var steady = new Sparkline { Values = [Five, double.NaN, Nine, Five] };

        await Assert.That(ChartText.Trend(rising)).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"{Twelve} to {Thirty}, rising"));
        await Assert.That(ChartText.Trend(falling)).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"{Words}: {Twelve} to {Thirty}, falling"));
        await Assert.That(ChartText.Trend(steady)).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"{Five} to {Nine}, steady"));
    }

    /// <summary>Checks a sparkline with no finite values says so, or gives its words alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trend_WithoutValues_SaysSo()
    {
        using var none = new Sparkline { Values = [double.NaN] };
        using var named = new Sparkline { Text = Words };

        await Assert.That(ChartText.Trend(none)).IsEqualTo("no values");
        await Assert.That(ChartText.Trend(named)).IsEqualTo(Words);
    }

    /// <summary>Checks a sparkline's summary uses the words it is given, and changing a word rewrites it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trend_UsesTheSparklinesOwnWords()
    {
        using var spark = new Sparkline { Values = [Twelve, Thirty], ToText = "a", RisingText = "monte", FallingText = "baisse", SteadyText = "stable", NoValuesText = "rien" };
        var rising = spark.Summary;
        spark.Values = [Thirty, Twelve];
        var falling = spark.Summary;
        spark.Values = [Five];
        var steady = spark.Summary;
        spark.Values = [];
        var none = spark.Summary;
        spark.NoValuesText = "vide";
        spark.NoValuesText = "vide";

        await Assert.That(rising).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"{Twelve} a {Thirty}, monte"));
        await Assert.That(falling).EndsWith("baisse");
        await Assert.That(steady).EndsWith("stable");
        await Assert.That(none).IsEqualTo("rien");
        await Assert.That(spark.Summary).IsEqualTo("vide");
    }

    /// <summary>Writes the read-out of a value into a buffer and gives it as a string.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The value.</param>
    /// <returns>The read-out.</returns>
    private static string Written(Chart chart, ChartPoint point)
    {
        var room = new char[RoomLength];
        return ChartText.TryWrite(chart, point, room, out var written) ? new(room, 0, written) : string.Empty;
    }
}
