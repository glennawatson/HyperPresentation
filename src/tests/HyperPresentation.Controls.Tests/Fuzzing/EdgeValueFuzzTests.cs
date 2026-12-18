// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives the drawing and measuring helpers values at and past the edges of their ranges.</summary>
public sealed class EdgeValueFuzzTests
{
    /// <summary>The largest length generated.</summary>
    private const int Long = 200;

    /// <summary>The most places in a trail.</summary>
    private const int MostItems = 4;

    /// <summary>The largest tile drawn for a glyph is smaller than this.</summary>
    private const int Huge = 600;

    /// <summary>One more tile than the shape cache keeps.</summary>
    private const int Tiles = 1025;

    /// <summary>Gets a name: none, empty, spaces, or any words.</summary>
    private static Gen<string?> Names { get; } = Gen.Frequency(
        (FuzzCounts.Rare, Gen.Const((string?)null)),
        (FuzzCounts.Common, Gen.String[Gen.Char["ab Zé9"], 0, MostItems + MostItems].Select(static name => (string?)name)));

    /// <summary>Verifies that any name, scale and text size give initials, a colour and sizes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNameAndSize_GivesInitialsAndMetrics()
    {
        var checkedCases = 0;
        Gen.Select(Names, Gen.Double.Special, Gen.Bool, Gen.Double.Special).Sample(
            (name, points, preview, scale) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = scope.Look(SoftPalettes.Light, preview);
                var initials = TokenPainter.Initials(name);
                _ = TokenPainter.AvatarColor(look, name);
                var metrics = ControlMetrics.For(scale, points);
                using var item = new MenuItem { Shortcut = name! };
                var row = default(MenuRow);
                var list = default(ListContent);
                var field = default(TextFieldContent);
                return initials.Length <= 1 + 1 + 1 + 1 && metrics.RowHeight > 0
                    && item.Shortcut.Length == (name?.Length ?? 0) && row.Text.Length == 0 && row.Shortcut.Length == 0 && list.Items.Count == 0
                    && field.Text.Length == 0 && field.Placeholder.Length == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a point against a box of any size gives a place in its range.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPointAndBox_GivesAPlace()
    {
        var checkedCases = 0;
        var box = Gen.Select(Gen.Int[0, Long], Gen.Int[0, Long], Gen.Int[0, Long], Gen.Int[0, Long], static (x, y, width, height) => new LayoutRect(x, y, width, height));
        var items = Gen.String[Gen.Char["ab"], 0, MostItems].Array[1, MostItems];
        Gen.Select(box, Gen.Int[-Long, Long + Long], Gen.Int[-Long, Long + Long], items, Gen.Int[0, MostItems]).Sample(
            (bounds, x, y, names, index) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                var look = scope.Look(SoftPalettes.Light, false);
                var share = SliderPainter.FractionAt(look, bounds, x, y, y % (1 + 1) == 0);
                var star = ChoicePainter.StarAt(look, bounds, index, x);
                var step = StepIndicatorPainter.StepAt(look, bounds, names, x);
                var crumb = BreadcrumbPainter.CrumbBounds(look, bounds, names, Math.Min(index, names.Length - 1));
                var across = bounds.X + (x % Math.Max(1, bounds.Width));
                var down = bounds.Y + (y % Math.Max(1, bounds.Height));
                var swatch = SwatchPainter.At(look, bounds, index, names.Length, across, down);
                _ = new SheetPlace(index, bounds, 1).ToWindow(x, y);
                return swatch < index * names.Length && share is >= 0 and <= 1 && star >= 0 && step >= -1 && step < names.Length && crumb.X >= bounds.X;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a glyph of any kind and size draws, and any piece of a shadow has a place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphAndShadowPiece_AreDrawn()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Long], Gen.Int[0, Huge], Gen.Int[1, 1 + 1 + 1], Gen.Int[0, Huge]).Sample(
            (kind, size, stroke, part) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                ShapePainter.Glyph(scope.Pass, scope.Shapes, (GlyphKind)(kind % ((int)GlyphKind.Minus + (1 + 1))), new(0, 0, size, size), uint.MaxValue, stroke);
                var area = ShadowRaster.AreaOf((ShadowPart)part, new(1, 1), Long);
                return area.Width == 1 && area.Height == 1;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a scroll bar with its own colours or none, an underline at any place and any glyph draw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyStylesAndPlaces_Draw()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Int[-1, MostItems + 1], Gen.Int[(int)GlyphKind.None, (int)GlyphKind.Minus + 1], Gen.Int[0, MostItems]).Sample(
            (track, coloured, index, glyph, rows) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                uint? color = coloured ? uint.MaxValue : null;
                var look = scope.Look(SoftPalettes.Light, false) with { ScrollBars = new(track, color, color) };
                ScrollPainter.Draw(scope.Pass, look, new(0, 0, Long, Long), 0, Long / (double)Huge, ControlState.None, coloured);
                Labels.Underline(scope.Pass, look, 0, 0, "ab", index, uint.MaxValue);
                _ = scope.Shapes.Glyph(new((GlyphKind)glyph, MostItems + MostItems, 1, uint.MaxValue));
                RangeSliderContent handles = new(index, index / (double)MostItems, track, 0, 0);
                _ = RangeSliderPainter.HandleAt(look, new(0, 0, Long, Long), handles, coloured ? Long : 0);
                SurfacePainter.Window(scope.Pass, look, new(0, 0, Long, Long));
                return new SheetLayout().RowTopOf(rows) == 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the shape cache keeps every tile the ended frame placed, and lets them go a frame later only when it keeps too many.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberOfTiles_IsTrimmedOnlyWhenTooManyAndUnused()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Gen.Int[0, MostItems], Gen.Int[Tiles, Tiles + MostItems]), Gen.Int).Sample(
            (tiles, seed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var scope = new FrameScope();
                for (var i = 0; i < tiles; i++)
                {
                    _ = scope.Shapes.Glyph(new(GlyphKind.Check, MostItems, 1, (uint)(seed + i)));
                }

                var sameFrame = scope.Shapes.Trim();
                var laterFrame = scope.Shapes.Trim();
                return !sameFrame && laterFrame == (tiles >= Tiles) && scope.Shapes.Count == (laterFrame ? 0 : tiles);
            },
            iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Verifies that pages are in the window of pages kept only near the current one, and a full cache or memory counts as short.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPageAndPressure_AreJudged()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Long], Gen.Int[0, Long], Gen.Bool, Gen.Bool, Gen.Int[-1, Long]).Sample(
            (page, near, high, full, limit) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var cache = new TileCache(1);
                if (full)
                {
                    cache.Add(default, new FakeSurface(1));
                }

                var pressed = MemoryPressure.IsHigh(near, limit);
                var preview = TileGrid.GetPreviewScale(new(limit, limit));
                var current = page + (near % (MostItems + MostItems)) - MostItems;
                var kept = NeighbourPages.IsInWindow(page, current);
                return preview > 0 && (!kept || page != current) && MemoryPressure.IsShort(cache, () => high) == (high || full) && pressed == (limit > 0 && near >= limit);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
