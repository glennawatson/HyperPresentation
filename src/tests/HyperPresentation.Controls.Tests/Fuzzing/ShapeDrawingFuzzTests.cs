// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Icons;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="ShapePainter"/>, <see cref="ShadowRaster"/>, <see cref="ShapeInk"/>, the breadcrumb painter, button faces and the look.</summary>
public sealed class ShapeDrawingFuzzTests
{
    /// <summary>The bytes of a pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The value the padding starts with.</summary>
    private const byte Untouched = 0xA5;

    /// <summary>The widest or tallest target.</summary>
    private const int MostSide = 30;

    /// <summary>The most bytes a row is padded by.</summary>
    private const int MostPadding = 8;

    /// <summary>The farthest a radius, line or reach is drawn.</summary>
    private const int MostEdge = 24;

    /// <summary>The widest pen.</summary>
    private const float WidestPen = 8;

    /// <summary>The most crumbs in a trail.</summary>
    private const int MostCrumbs = 6;

    /// <summary>The bits that make a colour visible.</summary>
    private const uint AlphaBits = 0xFF000000;

    /// <summary>Gets a colour, often one that cannot be seen.</summary>
    private static Gen<uint> Colors { get; } = Gen.OneOf(Gen.UInt, Gen.UInt.Select(static color => color & ~AlphaBits));

    /// <summary>Verifies that a colour is visible only with some opacity, and that boxes and shadows with nothing visible mark nothing and all repeat.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BoxesAndShadows_AnyColors_MarkOnlyWhatIsVisible()
    {
        var empty = PainterRuns.Pixels(static (_, _) => { });
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, Gen.Int[-1, MostEdge], Colors, Colors, Gen.Int[-1, MostEdge]).Sample(
            (bounds, radius, fill, border, line) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var box = PainterRuns.Pixels((pass, look) => ShapePainter.Box(pass, look.Shapes, bounds, radius, fill, border, line));
                var filled = PainterRuns.Pixels((pass, look) => ShapePainter.Fill(pass, look.Shapes, bounds, radius, fill));
                var outlined = PainterRuns.Pixels((pass, look) => ShapePainter.Outline(pass, look.Shapes, bounds, radius, border, line));
                var shadow = PainterRuns.Pixels((pass, look) => ShapePainter.Shadow(pass, look.Shapes, bounds, radius, line, fill));
                var seen = ShapePainter.Visible(fill);
                return seen == ((fill & AlphaBits) != 0)
                    && (seen || filled.AsSpan().SequenceEqual(empty))
                    && (seen || shadow.AsSpan().SequenceEqual(empty))
                    && (ShapePainter.Visible(border) || outlined.AsSpan().SequenceEqual(empty))
                    && (seen || ShapePainter.Visible(border) || box.AsSpan().SequenceEqual(empty))
                    && PainterRuns.Repeats((pass, look) => ShapePainter.Box(pass, look.Shapes, bounds, radius, fill, border, line));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a shadow piece has the documented sizes, writes inside its rows, and reads a reach or radius below zero as none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShadowRaster_AnyKey_StaysInTheRowsAndTreatsBelowZeroAsNone()
    {
        var parts = Enum.GetValues<ShadowPart>();
        var checkedCases = 0;
        Gen.Select(Gen.Int[-MostEdge, MostEdge], Gen.Int[-MostEdge, MostEdge], Gen.UInt, Gen.Int[0, parts.Length - 1], Gen.Int[0, MostPadding]).Sample(
            (reach, radius, color, part, padding) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var key = new ShadowKey(reach, radius, color, parts[part]);
                var none = new ShadowKey(Math.Max(0, reach), Math.Max(0, radius), color, parts[part]);
                var size = ShadowRaster.SizeOf(none);
                var width = Math.Max(1, size.Width);
                var height = Math.Max(1, size.Height);
                var stride = (width * PixelBytes) + padding;
                var first = Paint(width, height, stride, target => ShadowRaster.Write(target, key));
                var second = Paint(width, height, stride, target => ShadowRaster.Write(target, none));
                return ShadowRaster.SideOf(key) == ShadowRaster.BoxSideOf(key) + (reach + reach) && ShadowRaster.BoxSideOf(none) >= 0
                    && first.AsSpan().SequenceEqual(second) && PaddingUntouched(first, width, stride);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a drawn shape of any kind, colours and pen reads back, stays in its rows and draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShapeInk_AnyShape_StaysInTheRowsAndRepeats()
    {
        var kinds = Enum.GetValues<ShapeKind>();
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, kinds.Length - 1], Colors, Colors, Gen.Float[0, WidestPen], Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Int[0, MostPadding]).Sample(
            (kind, fill, stroke, pen, width, height, padding) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var path = new ImagePath();
                var outline = new ImagePath();
                var ink = new ShapeInk(kinds[kind], fill, stroke, pen, path, outline);
                var stride = (width * PixelBytes) + padding;
                var first = Paint(width, height, stride, target => ShapeRaster.Write(target, ink));
                var second = Paint(width, height, stride, target => ShapeRaster.Write(target, ink));
                return ink.Kind == kinds[kind] && ink.Fill == fill && ink.Stroke == stroke && ink.Width.CompareTo(pen) == 0 && ink.Path == path && ink.Outline == outline
                    && first.AsSpan().SequenceEqual(second) && PaddingUntouched(first, width, stride);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a trail of any crumbs measures finitely, grows with each crumb, and draws the same twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Breadcrumbs_AnyTrail_MeasureGrowsAndDrawsTheSame()
    {
        var checkedCases = 0;
        Gen.Select(PainterRuns.Boxes, PainterRuns.Words.Array[0, MostCrumbs], Gen.Int[-1, MostCrumbs], PainterRuns.States).Sample(
            (bounds, items, lit, state) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = TestLook.For(scope.Shapes);
                var size = BreadcrumbPainter.Measure(look, items);
                var longer = BreadcrumbPainter.Measure(look, [.. items, "more"]);
                return size.Width >= 0 && double.IsFinite(size.Width) && longer.Width >= size.Width
                    && PainterRuns.Repeats((pass, shown) => BreadcrumbPainter.Draw(pass, shown, bounds, items, lit, lit, state));
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a face is empty only with no picture and no glyph, and that a look keeps its pictures, scroll bars and text styles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task FacesAndLook_AnyNameAndGlyph_FollowTheirParts()
    {
        var glyphs = Enum.GetValues<GlyphKind>();
        var checkedCases = 0;
        using var shapes = new ShapeCache(new CpuSurfaceFactory());
        using var icons = new IconSet(BakedSamples.Target);
        Gen.Select(Gen.String, Gen.Int[0, glyphs.Length - 1], Gen.Bool, Gen.Bool).Sample(
            (name, glyph, hasIcons, always) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var set = hasIcons ? icons : null;
                var given = TestLook.For(shapes);
                var bare = new ControlLook(given.Palette, given.Metrics, shapes, given.Text);
                var look = bare with { Icons = set, ScrollBars = new(always, null, null) };
                var face = ButtonFace.Of(look, name, glyphs[glyph]);
                return face.Glyph == glyphs[glyph] && face.Image is null && face.IsEmpty == (glyphs[glyph] == GlyphKind.None)
                    && bare.Icons is null && !bare.ReduceMotion && look.Icons == set && look.ScrollBars.AlwaysShowTrack == always
                    && look.Strong.Size.CompareTo(look.Body.Size) == 0 && look.Strong != look.Body;
            },
            iter: FuzzCounts.Iterations,
            threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(Painting.Ink.Half + Shapes.Ink.Half).IsEqualTo(1);
    }

    /// <summary>Draws on a new target.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="stride">The bytes of a row.</param>
    /// <param name="write">What draws.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Paint(int width, int height, int stride, Func<RenderTarget, bool> write)
    {
        var bytes = new byte[stride * height];
        Array.Fill(bytes, Untouched);
        _ = write(new(bytes, width, height, stride));
        return bytes;
    }

    /// <summary>Tells whether no row's padding was written.</summary>
    /// <param name="bytes">The target's bytes.</param>
    /// <param name="width">The width.</param>
    /// <param name="stride">The bytes of a row.</param>
    /// <returns>Whether the padding is untouched.</returns>
    private static bool PaddingUntouched(byte[] bytes, int width, int stride)
    {
        for (var row = 0; row < bytes.Length; row += stride)
        {
            if (bytes.AsSpan(row + (width * PixelBytes), stride - (width * PixelBytes)).ContainsAnyExcept(Untouched))
            {
                return false;
            }
        }

        return true;
    }
}
