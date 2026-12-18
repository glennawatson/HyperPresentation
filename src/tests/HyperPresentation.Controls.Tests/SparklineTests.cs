// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a sparkline is one text line high, draws its values once, and tells screen readers the span and direction of its values.</summary>
public sealed class SparklineTests
{
    /// <summary>The sparkline's width in pixels.</summary>
    private const int Wide = 120;

    /// <summary>The sparkline's height in pixels.</summary>
    private const int Tall = 40;

    /// <summary>A value in the examples.</summary>
    private const double Peak = 30;

    /// <summary>The most values a sample has.</summary>
    private const int MostValues = 300;

    /// <summary>The share of the width, as a divisor, that lands in the first of three bars.</summary>
    private const double FirstBarShare = 0.17;

    /// <summary>A value of twelve.</summary>
    private const double Twelve = 12;

    /// <summary>A value of twenty.</summary>
    private const double Twenty = 20;

    /// <summary>The widest a sample's sparkline is.</summary>
    private const int WidestSample = 200;

    /// <summary>Checks a new sparkline is an empty line sparkline and null settings become empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Defaults_AreEmpty()
    {
        using var spark = new Sparkline { Values = null!, Text = null! };

        await Assert.That(spark.Kind).IsEqualTo(ChartKind.Line);
        await Assert.That(spark.Values).IsEmpty();
        await Assert.That(spark.Text).IsEmpty();
        await Assert.That(spark.Summary).IsEqualTo("no values");
    }

    /// <summary>Checks the sparkline is measured one text line high.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Measure_IsOneTextLineHigh()
    {
        using var driver = new ElementDriver(new Column());
        var look = driver.Host.Look;

        var size = ElementKinds.Measure(look, new Sparkline());

        await Assert.That(size!.Value.Height).IsEqualTo(look.Text.LineHeight(look.Body));
        await Assert.That(size.Value.Width).IsGreaterThan(0);
    }

    /// <summary>Checks the role is an image and the name gives the words, span and direction.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Accessibility_GivesWordsSpanAndDirection()
    {
        using var spark = new Sparkline { Text = "Visitors", Values = [Twelve, Peak, Twenty, Peak] };

        await Assert.That(ElementKinds.Role(spark)).IsEqualTo(AccessibleRole.Image);
        await Assert.That(ElementKinds.NameOf(spark)).IsEqualTo("Visitors: 12 to 30, rising");
        await Assert.That(ElementKinds.TakesKeyboard(spark)).IsFalse();
    }

    /// <summary>Checks changing the words or kind updates the summary and picture, and refreshing redraws in-place changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_UpdateTheSummaryAndPicture()
    {
        var values = new double[] { 1, Peak, Peak };
        using var spark = new Sparkline { Width = Wide, Height = Tall, Kind = ChartKind.Bar, Values = values };
        using var driver = Driver(spark);
        var colour = ChartColors.Series(driver.Host.Look, 0, false);
        var x = (int)(spark.Bounds.X + (Wide * FirstBarShare));
        var y = (int)(spark.Bounds.Y + 1);
        var flat = driver.Frame.Pixel(x, y);

        values[0] = Peak;
        spark.Refresh();
        driver.Repaint();
        var tall = driver.Frame.Pixel(x, y);
        spark.Text = "Load";
        spark.Kind = ChartKind.Area;
        driver.Repaint();

        await Assert.That(flat).IsNotEqualTo(colour);
        await Assert.That(tall).IsEqualTo(colour);
        await Assert.That(spark.Summary).IsEqualTo("Load: 30 to 30, steady");
    }

    /// <summary>Checks a sparkline draws when disabled, with one value, with none, with values that are not finite, and in a box with no room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Paint_DrawsEveryState()
    {
        using var spark = new Sparkline { Width = Wide, Height = Tall, Values = [1] };
        using var driver = Driver(spark);
        spark.IsEnabled = false;
        driver.Repaint();
        spark.IsEnabled = true;
        spark.Values = [];
        driver.Repaint();
        spark.Values = [double.NaN, double.PositiveInfinity];
        driver.Repaint();
        spark.Values = [1, Peak, 1];
        spark.Width = 0;
        driver.Repaint();

        await Assert.That(spark.Raster.Surface).IsNotNull();
    }

    /// <summary>Checks disposing lets the picture go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_LetsThePictureGo()
    {
        var spark = new Sparkline { Width = Wide, Height = Tall, Values = [1, Peak] };
        using var driver = Driver(spark);

        spark.Dispose();

        await Assert.That(spark.Raster.Surface).IsNull();
    }

    /// <summary>Checks any values, kind and size draw without trouble and give a summary.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyValues_DrawAndSummarise()
    {
        var value = Gen.Frequency((1, Gen.Const(double.NaN)), (1, Gen.Const(double.NegativeInfinity)), (MostValues, Gen.Double[-Peak * Peak, Peak * Peak]));
        Gen.Select(value.Array[0, MostValues], Gen.Enum<ChartKind>(), Gen.Int[0, WidestSample], Gen.Bool).Sample(static (values, kind, width, enabled) =>
        {
            using var spark = new Sparkline { Width = width, Height = Tall, Kind = kind, Values = values, IsEnabled = enabled };
            using var driver = Driver(spark);
            return spark.Summary.Length > 0;
        });
    }

    /// <summary>Puts a sparkline in a column over a frame and draws it.</summary>
    /// <param name="spark">The sparkline.</param>
    /// <returns>The driver.</returns>
    private static ElementDriver Driver(Sparkline spark)
    {
        var column = new Column();
        column.Add(spark);
        var driver = new ElementDriver(column, Wide + Wide, Tall + Tall);
        driver.Repaint();
        return driver;
    }
}
