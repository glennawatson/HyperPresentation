// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the rasters that fill a target with one picture, and the pixel boxes that place them: they stay in their rows and give the same pixels every time.</summary>
public sealed class RasterFuzzTests
{
    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The value the bytes start with, so a write outside the pixels shows.</summary>
    private const byte Untouched = 0xA5;

    /// <summary>The widest a target is drawn.</summary>
    private const int MostSide = 14;

    /// <summary>The most bytes a row of a target is padded by.</summary>
    private const int MostPadding = 8;

    /// <summary>The largest corner radius drawn.</summary>
    private const int MostRadius = 20;

    /// <summary>The largest stroke drawn.</summary>
    private const int MostStroke = 6;

    /// <summary>The largest glyph drawn.</summary>
    private const int MostGlyph = 24;

    /// <summary>The farthest a bounds value is drawn from the origin.</summary>
    private const double FarthestBound = 300;

    /// <summary>Gets the shape of a target: its width, height and the bytes each row is padded by.</summary>
    private static Gen<TargetShape> Shapes { get; } = Gen.Select(
        Gen.Int[1, MostSide],
        Gen.Int[1, MostSide],
        Gen.Int[0, MostPadding],
        static (width, height, padding) => new TargetShape(width, height, padding));

    /// <summary>Verifies that every colour raster stays inside the pixels of each row, never fails and gives the same pixels twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ColorRasters_AnyTargetAndColor_StayInTheRowsAndRepeat()
    {
        var checkedCases = 0;
        Gen.Select(Shapes, Gen.UInt, Gen.Float, Gen.Int[0, Enum.GetValues<ColorModel>().Length - 1].Select(static number => (ColorModel)number)).Sample(
            (shape, color, hue, model) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Array.TrueForAll(
                    Painters(color, hue, model),
                    painter => Repeats(shape, painter));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a corner is drawn inside the rows, repeats, and puts the circle's centre at the corner that faces into the box.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task CornerRaster_AnyKey_StaysInTheRowsAndCentresOnTheInnerCorner()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostRadius], Gen.Int[-1, MostStroke], Gen.UInt, Gen.UInt, Gen.Int[0, Enum.GetValues<Corner>().Length - 1].Select(static number => (Corner)number)).Sample(
            (radius, line, fill, border, corner) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new CornerKey(radius, line, fill, border, corner);
                var centre = CornerRaster.CentreOf(corner, radius);
                var onRight = corner is Corner.TopRight or Corner.BottomRight;
                var onBottom = corner is Corner.BottomLeft or Corner.BottomRight;
                var shape = new TargetShape(radius, radius, 0);
                return RepeatsAndDraws(shape, target => CornerRaster.Write(target, key))
                    && centre == new Vector2(onRight ? 0 : radius, onBottom ? 0 : radius);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every glyph, drawn at any size and stroke, stays inside the rows and repeats, and that a star always has an outline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task GlyphRaster_AnyKey_StaysInTheRowsAndRepeats()
    {
        var kinds = Enum.GetValues<GlyphKind>();
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, kinds.Length - 1], Gen.Int[1, MostGlyph], Gen.Int[0, MostStroke], Gen.UInt, Gen.Bool).Sample(
            (kindAt, size, stroke, color, filled) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new GlyphKey(kinds[kindAt], size, stroke, color);
                var shape = new TargetShape(size, size, 0);
                GlyphRaster.Star(filled, size, Math.Max(1, stroke), new());
                GlyphRaster.Outline(kinds[kindAt], size, Math.Max(1, stroke), new());
                return RepeatsAndDraws(shape, target => GlyphRaster.Write(target, key));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that an outline with a stroke that is not positive is refused for a glyph made of strokes, and that a glyph made of none asks for no width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Outline_AWidthThatIsNotPositive_IsRefusedOnlyWhereStrokesAreDrawn()
    {
        var kinds = Enum.GetValues<GlyphKind>();
        GlyphKind[] stroked = [.. kinds.Where(static kind => kind is >= GlyphKind.Check and <= GlyphKind.Minus && kind != GlyphKind.Dot)];
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, kinds.Length - 1], Gen.Float[-MostStroke, 0], Gen.Int[1, MostGlyph]).Sample(
            (kindAt, width, size) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var kind = kinds[kindAt];
                var refused = false;
                try
                {
                    GlyphRaster.Outline(kind, size, width, new());
                }
                catch (ArgumentOutOfRangeException)
                {
                    refused = true;
                }

                return refused == (stroked.Contains(kind) || kind == GlyphKind.StarOutline);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that every kind of shape, with any colours and width, stays inside the rows and repeats.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShapeRaster_AnyInk_StaysInTheRowsAndRepeats()
    {
        var kinds = Enum.GetValues<ShapeKind>();
        var checkedCases = 0;
        Gen.Select(Shapes, Gen.Int[0, kinds.Length - 1], Gen.UInt, Gen.UInt, Gen.Float[0, MostStroke]).Sample(
            (shape, kindAt, fill, stroke, width) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return RepeatsAndDraws(shape, target => ShapeRaster.Write(target, new(kinds[kindAt], fill, stroke, width, new(), new())));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a pixel box is the rounded edges of the bounds, is empty exactly when it has no width or height, and keeps its parts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PixelBox_AnyBounds_IsTheRoundedEdges()
    {
        Gen.Select(
            Gen.Double[-FarthestBound, FarthestBound],
            Gen.Double[-FarthestBound, FarthestBound],
            Gen.Double[-FarthestBound, FarthestBound],
            Gen.Double[-FarthestBound, FarthestBound]).Sample(
            static (x, y, width, height) =>
            {
                var bounds = new LayoutRect(x, y, width, height);
                var box = PixelBox.Of(bounds);
                var left = (int)Math.Round(x);
                var top = (int)Math.Round(y);
                return box.X == left && box.Y == top && box.Width == (int)Math.Round(bounds.Right) - left && box.Height == (int)Math.Round(bounds.Bottom) - top
                    && box.IsEmpty == (box.Width <= 0 || box.Height <= 0) && box == new PixelBox(box.X, box.Y, box.Width, box.Height);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(new PixelBox(0, 0, 0, 1).IsEmpty).IsTrue();
        await Assert.That(new PixelBox(0, 0, 1, 1).IsEmpty).IsFalse();
    }

    /// <summary>Makes every colour raster, each as a call on a target.</summary>
    /// <param name="color">The colour.</param>
    /// <param name="hue">The hue.</param>
    /// <param name="model">The colour model.</param>
    /// <returns>The calls.</returns>
    private static Action<RenderTarget>[] Painters(uint color, float hue, ColorModel model) =>
    [
        target => ColorRasters.Square(target, hue),
        target => ColorRasters.Square(target, hue, model),
        target => ColorRasters.RgbPlane(target, color),
        target => ColorRasters.Wheel(target, model),
        ColorRasters.HueBar,
        target => ColorRasters.LevelBar(target, color, model),
        target => ColorRasters.BlueBar(target, color),
        target => ColorRasters.AlphaBar(target, color),
    ];

    /// <summary>Runs a raster twice on targets of a shape, checking it never touches the padding of a row and gives the same pixels each time.</summary>
    /// <param name="shape">The target's shape.</param>
    /// <param name="paint">The raster.</param>
    /// <returns>Whether the padding is untouched and the pixels repeat.</returns>
    private static bool Repeats(TargetShape shape, Action<RenderTarget> paint)
    {
        var first = Paint(shape, paint);
        var second = Paint(shape, paint);
        var stride = (shape.Width * PixelBytes) + shape.Padding;
        for (var row = 0; row < shape.Height; row++)
        {
            for (var pad = shape.Width * PixelBytes; pad < stride; pad++)
            {
                if (first[(row * stride) + pad] != Untouched)
                {
                    return false;
                }
            }
        }

        return first.AsSpan().SequenceEqual(second);
    }

    /// <summary>Runs a raster on a new target of a shape.</summary>
    /// <param name="shape">The target's shape.</param>
    /// <param name="paint">The raster.</param>
    /// <returns>The bytes of the target.</returns>
    private static byte[] Paint(TargetShape shape, Action<RenderTarget> paint)
    {
        var stride = (shape.Width * PixelBytes) + shape.Padding;
        var bytes = new byte[stride * shape.Height];
        Array.Fill(bytes, Untouched);
        paint(new(bytes, shape.Width, shape.Height, stride));
        return bytes;
    }

    /// <summary>Runs a raster that answers whether it drew, requiring that it did.</summary>
    /// <param name="shape">The target's shape.</param>
    /// <param name="write">The raster.</param>
    /// <returns>Whether the padding is untouched, the pixels repeat and the raster drew.</returns>
    private static bool RepeatsAndDraws(TargetShape shape, Func<RenderTarget, bool> write)
    {
        var drew = true;
        return Repeats(shape, target => drew &= write(target)) && drew;
    }

    /// <summary>The shape of a target.</summary>
    /// <param name="Width">The width in pixels.</param>
    /// <param name="Height">The height in pixels.</param>
    /// <param name="Padding">The bytes each row is padded by.</param>
    private sealed record TargetShape(int Width, int Height, int Padding);
}
