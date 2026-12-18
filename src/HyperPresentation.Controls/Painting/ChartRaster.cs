// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Numerics;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Draws a chart's grid, lines, areas and bars into the pixels of a surface. A surface is written only when the data, the size or the
/// colours change, so the cost of a long series is paid once and every frame after is a single blit.
/// </summary>
public static class ChartRaster
{
    /// <summary>The points a column adds to a skyline: where its top starts and where it ends.</summary>
    private const int SkylinePerColumn = 2;

    /// <summary>The points that start and end a skyline at zero.</summary>
    private const int SkylineEnds = 2;

    /// <summary>Writes a chart's picture into a surface's pixels.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <returns><see langword="true"/> once written.</returns>
    public static bool Write(RenderTarget target, in ChartInk ink)
    {
        ArgumentNullException.ThrowIfNull(ink.Series);
        ArgumentNullException.ThrowIfNull(ink.Look);
        ArgumentNullException.ThrowIfNull(ink.Path);
        RenderTargetShapes.Clear(target);
        var plot = new Vector2(target.Width, target.Height);
        var stroke = ChartColors.StrokeOf(ink.Look);
        var frame = new ChartFrame(ink.Kind, plot, ink.Scale, ink.PointCount, stroke * Ink.Half);
        if (ink.HasGrid)
        {
            Grid(target, ink, plot);
        }

        for (var i = 0; i < ink.Series.Count; i++)
        {
            var color = ChartColors.Series(ink.Look, i, ink.Faded);
            if (ink.Kind == ChartKind.Bar)
            {
                Bars(target, ink, frame, i, color);
            }
            else
            {
                Line(target, ink, frame, i, color);
            }
        }

        return true;
    }

    /// <summary>Draws a line through a series, with the space under it filled for an area.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <param name="frame">How values map onto the surface.</param>
    /// <param name="series">The series' place.</param>
    /// <param name="color">The series' colour.</param>
    private static void Line(RenderTarget target, in ChartInk ink, in ChartFrame frame, int series, uint color)
    {
        using var lease = new ChartValues(ink.Series[series].Values);
        var buffer = ArrayPool<Vector2>.Shared.Rent(ChartGeometry.PointRoom(ink.PointCount, frame.Plot.X));
        try
        {
            var written = ChartGeometry.Collect(lease.Span, frame, buffer);
            var path = ink.Path;
            path.Clear();
            if (written == 0)
            {
                return;
            }

            if (ink.Kind == ChartKind.Area && written > 1)
            {
                AddArea(buffer, written, (float)ChartGeometry.YOf(0, ink.Scale, frame.Plot.Y), path);
                RenderTargetShapes.Fill(target, path, ChartColors.AreaOf(color), ImageFillRule.NonZero);
                path.Clear();
            }

            AddLine(buffer.AsSpan(0, written), (float)(frame.Edge + frame.Edge), path);
            RenderTargetShapes.Fill(target, path, color, ImageFillRule.NonZero);
        }
        finally
        {
            ArrayPool<Vector2>.Shared.Return(buffer);
        }
    }

    /// <summary>Adds the outline of a polygon from a line down to a floor, using the two spare places after the line's points to close it.</summary>
    /// <param name="points">The line's points, with room for the closing points after them.</param>
    /// <param name="written">How many points the line has.</param>
    /// <param name="floor">The distance from the top the area is filled down to.</param>
    /// <param name="path">The path.</param>
    private static void AddArea(Vector2[] points, int written, float floor, ImagePath path)
    {
        points[written] = new(points[written - 1].X, floor);
        points[written + 1] = new(points[0].X, floor);
        _ = path.AddPolygon(points.AsSpan(0, written + ChartGeometry.ClosingPoints));
    }

    /// <summary>Adds the outline of a line through points, or a dot for one point.</summary>
    /// <param name="points">The points.</param>
    /// <param name="width">The line's width.</param>
    /// <param name="path">The path.</param>
    private static void AddLine(ReadOnlySpan<Vector2> points, float width, ImagePath path)
    {
        if (points.Length == 1)
        {
            _ = path.AddEllipse(points[0], new(width, width));
            return;
        }

        ImageStrokes.Outline(points, closed: false, new(width, ImageLineCap.Round, ImageLineJoin.Round), path);
    }

    /// <summary>Draws a series' bars up or down from zero; when there are more places than pixels, each pixel column shows its biggest value.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <param name="frame">How values map onto the surface.</param>
    /// <param name="series">The series' place.</param>
    /// <param name="color">The series' colour.</param>
    private static void Bars(RenderTarget target, in ChartInk ink, in ChartFrame frame, int series, uint color)
    {
        var path = ink.Path;
        path.Clear();
        var count = ink.PointCount;
        var zero = ChartGeometry.YOf(0, ink.Scale, frame.Plot.Y);
        if (count > 0 && ChartGeometry.BarOf(frame.Plot.X, count, ink.Series.Count, 0, 0).Width >= 1)
        {
            AddBars(ink, frame, series, zero, path);
        }
        else
        {
            AddColumns(ink, frame, series, zero, path);
        }

        RenderTargetShapes.Fill(target, path, color, ImageFillRule.NonZero);
    }

    /// <summary>Adds a bar for each place of a series.</summary>
    /// <param name="ink">What to draw.</param>
    /// <param name="frame">How values map onto the surface.</param>
    /// <param name="series">The series' place.</param>
    /// <param name="zero">Zero's distance from the top.</param>
    /// <param name="path">The path.</param>
    private static void AddBars(in ChartInk ink, in ChartFrame frame, int series, double zero, ImagePath path)
    {
        using var lease = new ChartValues(ink.Series[series].Values);
        var values = lease.Span;
        for (var i = 0; i < values.Length && i < ink.PointCount; i++)
        {
            if (!double.IsFinite(values[i]))
            {
                continue;
            }

            var bar = ChartGeometry.BarOf(frame.Plot.X, ink.PointCount, ink.Series.Count, series, i);
            AddBar(path, bar.X, bar.Width, ChartGeometry.YOf(values[i], ink.Scale, frame.Plot.Y), zero);
        }
    }

    /// <summary>
    /// Adds the outline of a series with more places than pixels: each pixel column is one pixel wide at the column's biggest value, and a
    /// run of columns is one skyline polygon from zero, which has far fewer edges to fill than a rectangle for each column.
    /// </summary>
    /// <param name="ink">What to draw.</param>
    /// <param name="frame">How values map onto the surface.</param>
    /// <param name="series">The series' place.</param>
    /// <param name="zero">Zero's distance from the top.</param>
    /// <param name="path">The path.</param>
    private static void AddColumns(in ChartInk ink, in ChartFrame frame, int series, double zero, ImagePath path)
    {
        using var lease = new ChartValues(ink.Series[series].Values);
        var values = lease.Span;
        var columns = ChartGeometry.Columns(frame.Plot.X);
        var points = ArrayPool<Vector2>.Shared.Rent((columns * SkylinePerColumn) + SkylineEnds);
        try
        {
            var written = 0;
            for (var column = 0; column < columns; column++)
            {
                var value = ChartGeometry.Largest(values, (int)((long)column * ink.PointCount / columns), (int)((long)(column + 1) * ink.PointCount / columns));
                if (!double.IsFinite(value))
                {
                    written = EndRun(path, points, written, column, zero);
                    continue;
                }

                var y = (float)Thickened(ChartGeometry.YOf(value, ink.Scale, frame.Plot.Y), zero);
                if (written == 0)
                {
                    points[0] = new(column, (float)zero);
                    written = 1;
                }

                points[written] = new(column, y);
                points[written + 1] = new(column + 1, y);
                written += SkylinePerColumn;
            }

            _ = EndRun(path, points, written, columns, zero);
        }
        finally
        {
            ArrayPool<Vector2>.Shared.Return(points);
        }
    }

    /// <summary>Closes the run of columns written so far down to zero and adds it to the path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="points">The run's points.</param>
    /// <param name="written">How many points the run has; none when no run is open.</param>
    /// <param name="end">The place after the run's last column.</param>
    /// <param name="zero">Zero's distance from the top.</param>
    /// <returns>Zero, as no run is open after.</returns>
    private static int EndRun(ImagePath path, Vector2[] points, int written, int end, double zero)
    {
        if (written == 0)
        {
            return 0;
        }

        points[written] = new(end, (float)zero);
        _ = path.AddPolygon(points.AsSpan(0, written + 1));
        return 0;
    }

    /// <summary>Gets the height of a bar's end that is at least one pixel from zero, so every value shows.</summary>
    /// <param name="y">The value's distance from the top.</param>
    /// <param name="zero">Zero's distance from the top.</param>
    /// <returns>The distance from the top of the bar's end.</returns>
    private static double Thickened(double y, double zero) => Math.Abs(y - zero) < 1 ? zero + (y < zero ? -1 : 1) : y;

    /// <summary>Adds a bar to a path: a rectangle between a value's height and zero, at least one pixel thick so every value shows.</summary>
    /// <param name="path">The path.</param>
    /// <param name="x">The bar's left.</param>
    /// <param name="width">The bar's width.</param>
    /// <param name="y">The value's distance from the top.</param>
    /// <param name="zero">Zero's distance from the top.</param>
    private static void AddBar(ImagePath path, double x, double width, double y, double zero) =>
        _ = path.AddRectangle(new((float)x, (float)Math.Min(y, zero)), new((float)width, (float)Math.Max(Math.Abs(y - zero), 1)));

    /// <summary>Draws a line across the plot at each tick of the scale.</summary>
    /// <param name="target">The surface's pixels.</param>
    /// <param name="ink">What to draw.</param>
    /// <param name="plot">The surface's width and height.</param>
    private static void Grid(RenderTarget target, in ChartInk ink, Vector2 plot)
    {
        var path = ink.Path;
        path.Clear();
        var thickness = Math.Max(1, ink.Look.Metrics.Line);
        for (var tick = 0; tick < ink.Scale.TickCount; tick++)
        {
            var y = Math.Round(ChartGeometry.YOf(ink.Scale.ValueOfTick(tick), ink.Scale, plot.Y) - (thickness * Ink.Half));
            _ = path.AddRectangle(new(0, (float)Math.Clamp(y, 0, Math.Max(0, plot.Y - thickness))), new(plot.X, thickness));
        }

        RenderTargetShapes.Fill(target, path, ChartColors.Grid(ink.Look), ImageFillRule.NonZero);
    }
}
