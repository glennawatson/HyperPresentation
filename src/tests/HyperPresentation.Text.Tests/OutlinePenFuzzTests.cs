// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Draws random polylines and curves through the pen and checks every point lands where the pixel formula puts it.</summary>
public sealed class OutlinePenFuzzTests
{
    /// <summary>The most points in a polyline.</summary>
    private const int MostPoints = 8;

    /// <summary>The largest scale, in pixels of a font unit.</summary>
    private const int MostScale = 50;

    /// <summary>The generator of a point in font units.</summary>
    private static readonly Gen<Vector2> Points = Gen.Select(FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (x, y) => new Vector2(x, y));

    /// <summary>The generator of polylines whose points all differ, so no line has no length and is dropped.</summary>
    private static readonly Gen<Vector2[]> DistinctPoints = Points.Array[2, MostPoints].Where(static points => points.Distinct().Count() == points.Length);

    /// <summary>Verifies each line to a point ends on the pixel of that point: the origin plus the point scaled across, and the baseline minus the point scaled up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPolyline_EndsOnThePixelsOfItsPoints()
    {
        var cases = new CaseCount();
        var scales = Gen.OneOf(Gen.Int[1, MostScale], Gen.Int[-MostScale, -1]).Select(static scale => (float)scale);
        Gen.Select(DistinctPoints, scales, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate).Sample(
            (points, scale, originX, baseline) =>
            {
                _ = cases.Add();
                var path = new ImagePath();
                var pen = new OutlinePen(path, scale, originX, baseline);
                pen.MoveTo(points[0].X, points[0].Y);
                for (var i = 1; i < points.Length; i++)
                {
                    pen.LineTo(points[i].X, points[i].Y);
                }

                pen.Close();
                ImagePathSegment[] segments = [.. path.GetSegments()];
                var ok = segments.Length >= points.Length - 1;
                for (var i = 1; ok && i < points.Length; i++)
                {
                    var expected = new Vector2(originX + (points[i].X * scale), baseline - (points[i].Y * scale));
                    ok = FuzzFloats.Near(segments[i - 1].To.X, expected.X) && FuzzFloats.Near(segments[i - 1].To.Y, expected.Y);
                }

                return ok;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a curve of either kind ends on the pixel of its end point.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCurve_EndsOnThePixelOfItsEndPoint()
    {
        var cases = new CaseCount();
        var scales = Gen.OneOf(Gen.Int[1, MostScale], Gen.Int[-MostScale, -1]).Select(static scale => (float)scale);
        Gen.Select(Points, Points, Points, Points, scales, Gen.Bool).Sample(
            (start, control, second, end, scale, cubic) =>
            {
                _ = cases.Add();
                var path = new ImagePath();
                var pen = new OutlinePen(path, scale, 0, 0);
                pen.MoveTo(start.X, start.Y);
                if (cubic)
                {
                    pen.CubicTo(control.X, control.Y, second.X, second.Y, end.X, end.Y);
                }
                else
                {
                    pen.QuadraticTo(control.X, control.Y, end.X, end.Y);
                }

                ImagePathSegment[] segments = [.. path.GetSegments()];
                var isAPoint = start.Equals(end) && start.Equals(control) && (!cubic || start.Equals(second));
                return isAPoint || Array.Exists(segments, segment => FuzzFloats.Near(segment.To.X, end.X * scale) && FuzzFloats.Near(segment.To.Y, -end.Y * scale));
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
