// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Layouts;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a layout creates every element that shows something and sets every property it has.</summary>
public sealed class LayoutDisplayValuesTests
{
    /// <summary>Verifies the shared properties of every display element.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EveryDisplay_TakesTheSharedProperties()
    {
        var view = new DisplayValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        IElement[] elements =
        [
            view.Avatar, view.Badge, view.Breadcrumb, view.BusyIndicator, view.Canvas, view.Chart, view.EmptyState, view.Icon,
            view.ImageView, view.InfoBar, view.Label, view.Link, view.Meter, view.ProgressBar, view.ProgressRing, view.RichLabel,
            view.ScrollBar, view.Separator, view.Shape, view.Skeleton, view.Spacer, view.Sparkline, view.StepIndicator, view.Tag,
        ];

        foreach (var element in elements)
        {
            await Assert.That(SetValues.SharedOf(element)).IsEqualTo(SetValues.Shared).Because(element.Name);
        }
    }

    /// <summary>Verifies the properties of the elements that show words and pictures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WordsAndPictures_TakeTheirOwnProperties()
    {
        var view = new DisplayValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var picture = view.ImageView;
        var empty = view.EmptyState;
        var rich = view.RichLabel;

        await Assert.That(SetValues.Line(view.Avatar.Text, view.Avatar.Image!.Width, view.Avatar.Image.Bgra.ToArray())).IsEqualTo("Ada 1 [1,2,3,255]");
        await Assert.That(SetValues.Line(view.Badge.Text, view.Badge.Kind, view.Breadcrumb.Items, view.BusyIndicator.IsActive, view.BusyIndicator.Text))
            .IsEqualTo("Text Warning [a,b] True Loading");
        await Assert.That(SetValues.Line(empty.IconName, empty.Glyph, empty.Title, empty.Message)).IsEqualTo("icon Plus Title Message");
        await Assert.That(SetValues.Line(view.Icon.IconName, view.Icon.Glyph, view.Icon.IsLarge, view.Icon.Description)).IsEqualTo("icon Dot True Description");
        await Assert.That(SetValues.Line(picture.Image!.Height, picture.Description, picture.FrameVersion)).IsEqualTo("1 Description 4");
        await Assert.That(picture.Frames).IsSameReferenceAs(model.Frames);
        await Assert.That(SetValues.Line(view.InfoBar.Kind, view.InfoBar.Title, view.InfoBar.Message, view.InfoBar.IsClosable)).IsEqualTo("Error Title Message False");
        await Assert.That(SetValues.Line(view.Label.Text, view.Label.WidthTemplate, view.Label.Kind, view.Link.Text, view.Link.Target))
            .IsEqualTo("Text 000 Title Text https://example.org");
        await Assert.That(SetValues.Line(rich.Text, rich.FontFamily, rich.FontSize, rich.LineSpacing, rich.MaxLineChars, rich.Paper, rich.Ink))
            .IsEqualTo($"[a](b) [c](d) Mono 18 1.5 60 {0xFF101010U} {0xFFEEEEEEU}");
        await Assert.That(SetValues.Line(rich.Highlights[0].Start, rich.HoverLink, rich.FocusLink)).IsEqualTo("1 0 2");
    }

    /// <summary>Verifies the properties of the canvas, the chart and the sparkline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanvasAndCharts_TakeTheirOwnProperties()
    {
        var view = new DisplayValuesView();
        using var model = new ElementValuesModel();
        using var bindings = view.Bind(model);
        var canvas = view.Canvas;
        var chart = view.Chart;
        var spark = view.Sparkline;

        await Assert.That(canvas.Content).IsSameReferenceAs(model.CanvasContent);
        await Assert.That(canvas.AccessibleContent).IsSameReferenceAs(model.AccessibleTree);
        await Assert.That(SetValues.Line(canvas.Label, canvas.Role, canvas.IsFocusable, canvas.Cursor)).IsEqualTo("Label Image True Hand");
        await Assert.That(SetValues.Line(chart.Kind, chart.Series[0].Name, chart.Series[0].Values, chart.Labels, chart.Title)).IsEqualTo("Bar North [3,9] [a,b] Title");
        await Assert.That(SetValues.Line(chart.LineText, chart.AreaText, chart.BarText, chart.SeriesText, chart.ValuesText, chart.NoValuesText, chart.NoValueText, chart.ToText))
            .IsEqualTo("a b c d e f g h");
        await Assert.That(SetValues.Line(chart.Minimum, chart.Maximum, chart.HoverPoint.Index, chart.Plot.Width, chart.Edge)).IsEqualTo("1 20 1 3 5");
        await Assert.That(SetValues.Line(spark.Values, spark.Text, spark.ToText, spark.RisingText, spark.FallingText, spark.SteadyText, spark.NoValuesText, spark.Kind))
            .IsEqualTo("[1,2] a b c d e f Area");
    }

    /// <summary>Verifies the properties of the meters, shapes, bars and tags.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MetersShapesAndTags_TakeTheirOwnProperties()
    {
        var view = new DisplayValuesView();
        var meter = view.Meter;
        var bar = view.ScrollBar;
        var shape = view.Shape;
        var tag = view.Tag;
        var steps = view.StepIndicator;

        await Assert.That(SetValues.Line(meter.Maximum, meter.Value, meter.Warning, meter.Critical, meter.Text)).IsEqualTo("50 7 30 40 Text");
        await Assert.That(SetValues.Line(view.ProgressBar.Value, view.ProgressBar.IsIndeterminate, view.ProgressRing.Value, view.ProgressRing.Text))
            .IsEqualTo("0.5 True 0.5 Text");
        await Assert.That(SetValues.Line(bar.Maximum, bar.ViewportSize, bar.Step, bar.Value, bar.IsVertical, bar.Grip)).IsEqualTo("50 10 2 7 False 3");
        await Assert.That(SetValues.Line(shape.Kind, shape.Fill, shape.Stroke, shape.StrokeWidth, shape.Description))
            .IsEqualTo($"Ellipse {0xFF102030U} {0xFF405060U} 3 Description");
        await Assert.That(SetValues.Line(view.Skeleton.Shape, view.Skeleton.Lines, view.Skeleton.Text)).IsEqualTo("Circle 4 Text");
        await Assert.That(SetValues.Line(steps.Steps, steps.Current, steps.IsLinear, steps.HoverStep)).IsEqualTo("[a,b] 1 False 1");
        await Assert.That(SetValues.Line(tag.Text, tag.IsCheckable, tag.IsChecked, tag.IsRemovable, tag.HoverRemove)).IsEqualTo("Text True True True True");
    }
}
