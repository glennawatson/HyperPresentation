// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names a <see cref="Chart"/> and a <see cref="Sparkline"/>.</summary>
public static class ElementCharts
{
    /// <summary>How many of the narrowest button's widths a chart is wide.</summary>
    private const int WidthInButtons = 5;

    /// <summary>How many control heights a chart is high.</summary>
    private const int HeightInControls = 7;

    /// <summary>How many strokes wide the dot on the lit value is.</summary>
    private const int DotStrokes = 3;

    /// <summary>Half, for middles.</summary>
    private const double Half = 0.5;

    /// <summary>Measures a chart or a sparkline.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    public static ControlSize? Measure(ControlLook look, IElement element) => element switch
    {
        Chart => new ControlSize(look.Metrics.ButtonMinWidth * WidthInButtons, look.Metrics.ControlHeight * HeightInControls),
        Sparkline => new ControlSize(look.Metrics.ButtonMinWidth, look.Text.LineHeight(look.Body)),
        _ => null,
    };

    /// <summary>Draws a chart or a sparkline.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a chart or a sparkline.</returns>
    public static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        switch (element)
        {
            case Chart chart:
            {
                DrawChart(pass, look, chart, state);
                return true;
            }

            case Sparkline spark:
            {
                DrawSparkline(pass, look, spark, state);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Lets a chart use a key: Left and Right move along the chart, Up and Down between series, Home and End to its ends.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(IElement element, Key key)
    {
        if (element is not Chart chart || !chart.IsEnabled || chart.Series.Count == 0 || chart.PointCount == 0 || !IsNavigation(key))
        {
            return false;
        }

        var last = chart.PointCount - 1;
        var chosen = chart.Selected;
        var target = chosen.IsSet ? Moved(chosen, key, last) : new ChartPoint(0, key == Core.Input.Key.End ? last : 0);
        chart.Choose(Math.Clamp(target.Series, 0, chart.Series.Count - 1), Math.Clamp(target.Index, 0, last));
        return true;
    }

    /// <summary>Lights the value under the pointer.</summary>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit value changed.</returns>
    public static bool Hover(IElement element, double x, double y)
    {
        if (element is not Chart chart || !chart.IsEnabled)
        {
            return false;
        }

        var point = PointAt(chart, x, y);
        if (point == chart.HoverPoint)
        {
            return false;
        }

        chart.HoverPoint = point;
        chart.Invalidate(false);
        return true;
    }

    /// <summary>Puts out the lit value once the pointer leaves.</summary>
    /// <param name="element">The element.</param>
    public static void Leave(IElement element)
    {
        if (element is Chart chart)
        {
            chart.HoverPoint = ChartPoint.None;
        }
    }

    /// <summary>Chooses the value under a click.</summary>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    /// <returns><see langword="true"/> when it was a chart.</returns>
    public static bool Click(IElement element, double x, double y)
    {
        if (element is not Chart chart)
        {
            return false;
        }

        var point = PointAt(chart, x, y);
        chart.Choose(point.Series, point.Index);
        return true;
    }

    /// <summary>Gets the role of a chart or a sparkline: an image with a text summary.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    public static AccessibleRole? RoleOf(IElement element) => element is Chart or Sparkline ? AccessibleRole.Image : null;

    /// <summary>
    /// Gets the name a reader speaks: the value a chart has chosen, else its summary of the data; or a sparkline's words and span.
    /// A chart's name changes as the keyboard moves between values, so the reader speaks each one.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind.</returns>
    public static string? NameOf(IElement element) => element switch
    {
        Chart { Selected.IsSet: true } chart => chart.ChosenReading.Text(chart, chart.Selected),
        Chart chart => chart.Summary,
        Sparkline spark => spark.Summary,
        _ => null,
    };

    /// <summary>Gets the value a reader follows: the read-out of the value the chart's keyboard or last press chose.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The read-out, or <see langword="null"/> when it is not a chart or nothing is chosen.</returns>
    public static object? ValueOf(IElement element) => element is Chart { Selected.IsSet: true } chart ? chart.ChosenReading.Text(chart, chart.Selected) : null;

    /// <summary>Gets whether a key moves between a chart's values.</summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsNavigation(Key key) =>
        key is Core.Input.Key.Left or Core.Input.Key.Right or Core.Input.Key.Up or Core.Input.Key.Down or Core.Input.Key.Home or Core.Input.Key.End;

    /// <summary>Gets the value a navigation key moves to from a chosen value, before it is held to the chart.</summary>
    /// <param name="chosen">The chosen value.</param>
    /// <param name="key">The key.</param>
    /// <param name="last">The last place along the chart.</param>
    /// <returns>The value.</returns>
    private static ChartPoint Moved(ChartPoint chosen, Key key, int last) => key switch
    {
        Core.Input.Key.Right => chosen with { Index = chosen.Index + 1 },
        Core.Input.Key.Left => chosen with { Index = chosen.Index - 1 },
        Core.Input.Key.Down => chosen with { Series = chosen.Series + 1 },
        Core.Input.Key.Up => chosen with { Series = chosen.Series - 1 },
        Core.Input.Key.Home => chosen with { Index = 0 },
        _ => chosen with { Index = last },
    };

    /// <summary>Finds the value under a point of the window.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="x">The x in the window.</param>
    /// <param name="y">The y in the window.</param>
    /// <returns>The value, or <see cref="ChartPoint.None"/> when the point is off the plot or the chart has no values.</returns>
    private static ChartPoint PointAt(Chart chart, double x, double y)
    {
        var plot = chart.Plot;
        var count = chart.PointCount;
        var seriesCount = chart.Series.Count;
        if (count == 0 || seriesCount == 0 || !plot.Contains(x, y))
        {
            return ChartPoint.None;
        }

        var across = x - plot.X;
        var index = ChartGeometry.IndexAt(chart.Kind, count, plot.Width, chart.Edge, across);
        if (chart.Kind == ChartKind.Bar)
        {
            return new(ChartGeometry.BarSeriesAt(plot.Width, count, seriesCount, index, across), index);
        }

        var down = y - plot.Y;
        var nearest = 0;
        var best = double.PositiveInfinity;
        for (var s = 0; s < seriesCount; s++)
        {
            var value = ChartGeometry.ValueAt(chart.Series[s], index);
            var distance = double.IsFinite(value) ? Math.Abs(ChartGeometry.YOf(value, chart.Layout.Scale, plot.Height) - down) : double.PositiveInfinity;
            var closer = distance < best;
            nearest = closer ? s : nearest;
            best = closer ? distance : best;
        }

        return new(nearest, index);
    }

    /// <summary>Draws a chart: its frame, title, labels, the picture of its values, and the lit value with its read-out.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="state">Its state.</param>
    private static void DrawChart(IFramePass pass, ControlLook look, Chart chart, ControlState state)
    {
        var colors = Shades.View(look, state);
        var bounds = chart.Bounds;
        Frames.Draw(pass, look, bounds, colors);
        var layout = chart.Layout;
        layout.Update(chart, look);
        var inset = look.Metrics.Spacing;
        var top = bounds.Y + inset;
        if (chart.Title.Length > 0)
        {
            look.Text.Draw(pass, chart.Title, Math.Round(bounds.X + inset), Math.Round(top), colors.Text, look.Strong);
            top += look.Text.LineHeight(look.Strong) + inset;
        }

        var lineHeight = look.Text.LineHeight(look.Body);
        var left = bounds.X + inset + layout.YWidest + inset;
        var bottom = bounds.Bottom - inset - (chart.Labels.Count > 0 ? lineHeight + (inset >> 1) : 0);
        var plot = new LayoutRect(Math.Round(left), Math.Round(top), RasterSlot.PixelsOf(bounds.Right - inset - left), RasterSlot.PixelsOf(bottom - top));
        chart.Plot = plot;
        chart.Edge = ChartColors.StrokeOf(look) * Half;
        if (plot.Width < 1 || plot.Height < 1)
        {
            return;
        }

        var faded = Shades.Has(state, ControlState.Disabled);
        var surface = chart.Raster.Prepare(look.Shapes.Surfaces, (int)plot.Width, (int)plot.Height, chart.Version, ChartColors.Key(look, faded), out var stale);
        if (stale)
        {
            var ink = new ChartInk(chart.Series, chart.Kind, layout.Scale, chart.PointCount, look, true, faded, chart.Raster.Path);
            _ = surface.Write(ink, ChartRaster.Write);
        }

        pass.DrawSurface(surface, plot, false);
        DrawLabels(pass, look, chart, plot, faded ? Shades.Fade(look.Palette.View.InactiveForeground, look.Palette.View.Background) : look.Palette.View.InactiveForeground);
        DrawLit(pass, look, chart, plot);
    }

    /// <summary>Draws the value labels down the left of the plot and the labels along its bottom, as many as fit.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="plot">The plot.</param>
    /// <param name="color">The label colour.</param>
    private static void DrawLabels(IFramePass pass, ControlLook look, Chart chart, in LayoutRect plot, uint color)
    {
        var layout = chart.Layout;
        var style = look.Body;
        var lineHeight = look.Text.LineHeight(style);
        var inset = look.Metrics.Spacing;
        var bounds = chart.Bounds;
        for (var tick = 0; tick < layout.YLabels.Length; tick++)
        {
            var y = plot.Y + ChartGeometry.YOf(layout.Scale.ValueOfTick(tick), layout.Scale, plot.Height) - (lineHeight * Half);
            var top = Math.Min(Math.Max(y, bounds.Y), Math.Max(bounds.Y, bounds.Bottom - lineHeight));
            look.Text.Draw(pass, layout.YLabels[tick], Math.Round(plot.X - inset - layout.YWidths[tick]), Math.Round(top), color, style);
        }

        var labels = chart.Labels;
        var count = Math.Min(labels.Count, chart.PointCount);
        if (count == 0)
        {
            return;
        }

        var stride = (int)Math.Max(1, Math.Ceiling(count * (layout.XWidest + inset) / plot.Width));
        var row = Math.Round(plot.Bottom + (inset >> 1));
        for (var i = 0; i < count; i += stride)
        {
            var width = look.Text.Measure(labels[i], style);
            var centre = plot.X + ChartGeometry.XOf(chart.Kind, i, chart.PointCount, plot.Width, chart.Edge);
            look.Text.Draw(pass, labels[i], Math.Round(Math.Clamp(centre - (width * Half), bounds.X + inset, Math.Max(bounds.X + inset, bounds.Right - inset - width))), row, color, style);
        }
    }

    /// <summary>Marks the value under the pointer, or else the one the keyboard chose, and writes its read-out.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="plot">The plot.</param>
    private static void DrawLit(IFramePass pass, ControlLook look, Chart chart, in LayoutRect plot)
    {
        var lit = chart.HoverPoint.IsSet && chart.Holds(chart.HoverPoint) ? chart.HoverPoint : chart.Selected;
        if (!lit.IsSet || !chart.Holds(lit))
        {
            return;
        }

        var scale = chart.Layout.Scale;
        var value = ChartGeometry.ValueAt(chart.Series[lit.Series], lit.Index);
        var count = chart.PointCount;
        var color = ChartColors.Series(look, lit.Series, false);
        var line = look.Metrics.Line;
        var x = plot.X + ChartGeometry.XOf(chart.Kind, lit.Index, count, plot.Width, chart.Edge);
        var bar = ChartGeometry.BarOf(plot.Width, count, chart.Series.Count, lit.Series, lit.Index);
        if (chart.Kind == ChartKind.Bar && bar.Width >= 1)
        {
            var zero = ChartGeometry.YOf(0, scale, plot.Height);
            var y = double.IsFinite(value) ? ChartGeometry.YOf(value, scale, plot.Height) : zero;
            var box = new LayoutRect(plot.X + bar.X, plot.Y + Math.Min(y, zero), bar.Width, Math.Max(Math.Abs(y - zero), 1));
            ShapePainter.Box(pass, look.Shapes, box, 0, 0, look.Palette.View.Foreground, line);
        }
        else
        {
            pass.FillRect(new(Math.Round(x - (line * Half)), plot.Y, line, plot.Height), ChartColors.Grid(look));
            if (double.IsFinite(value))
            {
                var dot = chart.Edge * DotStrokes;
                var y = plot.Y + ChartGeometry.YOf(value, scale, plot.Height);
                ShapePainter.Glyph(pass, look.Shapes, GlyphKind.Dot, new(x - dot, y - dot, dot + dot, dot + dot), color);
            }
        }

        DrawReadOut(pass, look, chart, plot, lit, x);
    }

    /// <summary>Draws the text of the lit value in a small box at the top of the plot, on the side away from the value.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="chart">The chart.</param>
    /// <param name="plot">The plot.</param>
    /// <param name="lit">The lit value.</param>
    /// <param name="x">The lit value's x.</param>
    private static void DrawReadOut(IFramePass pass, ControlLook look, Chart chart, in LayoutRect plot, ChartPoint lit, double x)
    {
        var text = chart.LitReading.Characters(chart, lit);
        var style = look.Body;
        var inset = look.Metrics.Spacing;
        var width = Math.Min(look.Text.Measure(text, style) + inset + inset, plot.Width);
        var left = x < plot.X + (plot.Width * Half) ? plot.Right - width : plot.X;
        var box = new LayoutRect(Math.Round(left), Math.Round(plot.Y), Math.Round(width), look.Text.LineHeight(style) + inset);
        var view = look.Palette.View;
        ShapePainter.Box(pass, look.Shapes, box, look.Metrics.SmallRadius, view.Background, view.InactiveForeground, look.Metrics.Line);
        Labels.Centered(pass, look, box, text, view.Foreground, style);
    }

    /// <summary>Draws a sparkline: its picture, made again only when its data, size or colours change.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="spark">The sparkline.</param>
    /// <param name="state">Its state.</param>
    private static void DrawSparkline(IFramePass pass, ControlLook look, Sparkline spark, ControlState state)
    {
        var bounds = spark.Bounds;
        var width = RasterSlot.PixelsOf(bounds.Width);
        var height = RasterSlot.PixelsOf(bounds.Height);
        if (width <= 0 || height <= 0 || spark.Values.Count == 0)
        {
            return;
        }

        var faded = Shades.Has(state, ControlState.Disabled);
        var surface = spark.Raster.Prepare(look.Shapes.Surfaces, width, height, spark.Version, ChartColors.Key(look, faded), out var stale);
        if (stale)
        {
            var ink = new ChartInk(spark.AsSeries, spark.Kind, spark.Scale, spark.Values.Count, look, false, faded, spark.Raster.Path);
            _ = surface.Write(ink, ChartRaster.Write);
        }

        pass.DrawSurface(surface, new(bounds.X, bounds.Y, width, height), false);
    }
}
