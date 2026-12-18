// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the chart and sparkline the generator writes from ChartsView.ui.json, whose data is written inline in the layout.</summary>
public sealed class ChartLayoutTests
{
    /// <summary>The window's width.</summary>
    private const int Wide = 520;

    /// <summary>The window's height.</summary>
    private const int Tall = 340;

    /// <summary>The values of the sparkline the layout writes.</summary>
    private const int SparkValues = 4;

    /// <summary>A value of nine.</summary>
    private const double Nine = 9;

    /// <summary>A value of two.</summary>
    private const double Two = 2;

    /// <summary>A value with a fraction.</summary>
    private const double Fractional = 5.5;

    /// <summary>Verifies the series, labels and words written in the layout are on the chart as the layout wrote them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InlineData_IsOnTheChart()
    {
        var view = new ChartsView();
        using var content = view.Content;

        await Assert.That(view.Sales.Series.Count).IsEqualTo(Two);
        await Assert.That(view.Sales.Series[0].Name).IsEqualTo("North");
        await Assert.That(view.Sales.Series[0].Values[1]).IsEqualTo(Nine);
        await Assert.That(view.Sales.Series[1].Values[1]).IsEqualTo(Fractional);
        await Assert.That(view.Sales.Labels).IsEquivalentTo(["Jan", "Feb", "Mar"]);
        await Assert.That(view.Sales.Kind).IsEqualTo(ChartKind.Bar);
        await Assert.That(view.Trend.Values.Count).IsEqualTo(SparkValues);
    }

    /// <summary>Verifies the chart and sparkline written in the layout draw their data, and say it in the words the layout gave.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InlineData_DrawsAndIsSpoken()
    {
        var view = new ChartsView();
        using var driver = new ElementDriver(view.Content, Wide, Tall);
        driver.Repaint();
        var colour = ChartColors.Series(driver.Host.Look, 0, false);
        var plot = view.Sales.Plot;
        var found = false;
        for (var x = (int)plot.X; x < (int)plot.Right && !found; x++)
        {
            found = driver.Frame.Pixel(x, (int)plot.Bottom - 1) == colour;
        }

        await Assert.That(found).IsTrue();
        await Assert.That(view.Sales.Summary).IsEqualTo(string.Create(CultureInfo.CurrentCulture, $"Sales: bar chart, 2 series, 3 values. North: 3 ranging to 9. South: 2 ranging to {Fractional}."));
        await Assert.That(view.Trend.Summary).IsEqualTo("Visitors: 1 to 8, going up");
    }
}
