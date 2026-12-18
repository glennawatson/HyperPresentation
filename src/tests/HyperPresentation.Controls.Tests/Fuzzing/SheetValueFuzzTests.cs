// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the small value types of the sheet view: each field counts towards equality, and a frame places boxes by its offsets.</summary>
public sealed class SheetValueFuzzTests
{
    /// <summary>Gets any grid of tiles for a sheet.</summary>
    private static Gen<SheetGrid> Grids => Gen.Select(
        Gen.Int,
        Gen.Int,
        Gen.Float,
        Gen.Int,
        Gen.Int,
        Gen.Double,
        Gen.Double,
        static (sheet, scaleKey, scale, width, height, x, y) => new SheetGrid(sheet, scaleKey, scale, width, height, x, y));

    /// <summary>Gets any held place on a sheet.</summary>
    private static Gen<SheetHold> Holds => Gen.Select(
        Gen.Int,
        Gen.Double,
        Gen.Double,
        Gen.Double,
        Gen.Double,
        static (sheet, shareX, shareY, anchorX, anchorY) => new SheetHold(sheet, shareX, shareY, anchorX, anchorY));

    /// <summary>Gets any mark on a sheet.</summary>
    private static Gen<SheetMark> Marks => Gen.Select(
        Gen.Int,
        Gen.Double,
        Gen.Double,
        Gen.Double,
        Gen.Double,
        Gen.Enum<SheetMarkKind>(),
        static (sheet, x, y, width, height, kind) => new SheetMark(sheet, x, y, width, height, kind));

    /// <summary>Gets any point on a sheet.</summary>
    private static Gen<SheetPoint> Points => Gen.Select(Gen.Int, Gen.Double, Gen.Double, static (sheet, x, y) => new SheetPoint(sheet, x, y));

    /// <summary>Gets any span of text between two points.</summary>
    private static Gen<SheetSpan> Spans => Gen.Select(Points, Points, Gen.Bool, static (start, end, finished) => new SheetSpan(start, end, finished));

    /// <summary>Gets any rectangle.</summary>
    private static Gen<LayoutRect> Rects => Gen.Select(Gen.Double, Gen.Double, Gen.Double, Gen.Double, static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets any stamp of the view a frame was drawn for.</summary>
    private static Gen<SheetViewStamp> ViewStamps => Gen.Select(Gen.Int, Rects, Gen.Int, Gen.Int, static (id, view, scale, tone) => new SheetViewStamp(id, view, scale, tone));

    /// <summary>Gets any zoom ease.</summary>
    private static Gen<SheetZoomEase> Eases => Gen.Select(
        Gen.Bool,
        Gen.Double,
        Gen.Double,
        Gen.Long,
        Gen.Double,
        Gen.Double,
        static (running, from, to, started, x, y) => new SheetZoomEase(running, from, to, started, x, y));

    /// <summary>Gets any stamp of a frame.</summary>
    private static Gen<SheetFrameStamp> FrameStamps => Gen.Select(
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Bool,
        Gen.Bool,
        Gen.Int,
        Gen.Long,
        Gen.Long,
        static (generation, first, last, down, easing, count, bytes, preview) => new SheetFrameStamp(generation, first, last, down, easing, count, bytes, preview));

    /// <summary>Gets any tile key.</summary>
    private static Gen<TileKey> Keys => Gen.Select(
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Int,
        Gen.Short,
        Gen.Short,
        static (source, sheet, scale, tone, column, row) => new TileKey(source, sheet, scale, tone, column, row));

    /// <summary>Verifies grids, holds and marks are equal exactly when every field is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task GridHoldAndMark_EqualityCountsEveryField()
    {
        await Assert.That(static () => Grids.Equality(static fields => fields
            .Compared(static (value, field) => value with { Sheet = field }, Gen.Int)
            .Compared(static (value, field) => value with { ScaleKey = field }, Gen.Int)
            .Compared(static (value, field) => value with { Scale = field }, Gen.Float)
            .Compared(static (value, field) => value with { PixelWidth = field }, Gen.Int)
            .Compared(static (value, field) => value with { PixelHeight = field }, Gen.Int)
            .Compared(static (value, field) => value with { OriginX = field }, Gen.Double)
            .Compared(static (value, field) => value with { OriginY = field }, Gen.Double))).ThrowsNothing();

        await Assert.That(static () => Holds.Equality(static fields => fields
            .Compared(static (value, field) => value with { Sheet = field }, Gen.Int)
            .Compared(static (value, field) => value with { ShareX = field }, Gen.Double)
            .Compared(static (value, field) => value with { ShareY = field }, Gen.Double)
            .Compared(static (value, field) => value with { AnchorX = field }, Gen.Double)
            .Compared(static (value, field) => value with { AnchorY = field }, Gen.Double))).ThrowsNothing();

        await Assert.That(static () => Marks.Equality(static fields => fields
            .Compared(static (value, field) => value with { Sheet = field }, Gen.Int)
            .Compared(static (value, field) => value with { X = field }, Gen.Double)
            .Compared(static (value, field) => value with { Y = field }, Gen.Double)
            .Compared(static (value, field) => value with { Width = field }, Gen.Double)
            .Compared(static (value, field) => value with { Height = field }, Gen.Double)
            .Compared(static (value, field) => value with { Kind = field }, Gen.Enum<SheetMarkKind>()))).ThrowsNothing();
    }

    /// <summary>Verifies spans, stamps and eases are equal exactly when every field is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task SpanStampsAndEase_EqualityCountsEveryField()
    {
        await Assert.That(static () => Spans.Equality(static fields => fields
            .Compared(static (value, field) => value with { Start = field }, Points)
            .Compared(static (value, field) => value with { End = field }, Points)
            .Compared(static (value, field) => value with { IsFinished = field }, Gen.Bool))).ThrowsNothing();

        await Assert.That(static () => ViewStamps.Equality(static fields => fields
            .Compared(static (value, field) => value with { SourceId = field }, Gen.Int)
            .Compared(static (value, field) => value with { Viewport = field }, Rects)
            .Compared(static (value, field) => value with { ScaleKey = field }, Gen.Int)
            .Compared(static (value, field) => value with { ToneId = field }, Gen.Int))).ThrowsNothing();

        await Assert.That(static () => Eases.Equality(static fields => fields
            .Compared(static (value, field) => value with { IsRunning = field }, Gen.Bool)
            .Compared(static (value, field) => value with { From = field }, Gen.Double)
            .Compared(static (value, field) => value with { To = field }, Gen.Double)
            .Compared(static (value, field) => value with { Started = field }, Gen.Long)
            .Compared(static (value, field) => value with { AnchorX = field }, Gen.Double)
            .Compared(static (value, field) => value with { AnchorY = field }, Gen.Double))).ThrowsNothing();

        await Assert.That(static () => FrameStamps.Equality(static fields => fields
            .Compared(static (value, field) => value with { Generation = field }, Gen.Int)
            .Compared(static (value, field) => value with { First = field }, Gen.Int)
            .Compared(static (value, field) => value with { Last = field }, Gen.Int)
            .Compared(static (value, field) => value with { Down = field }, Gen.Bool)
            .Compared(static (value, field) => value with { Easing = field }, Gen.Bool)
            .Compared(static (value, field) => value with { Count = field }, Gen.Int)
            .Compared(static (value, field) => value with { Bytes = field }, Gen.Long)
            .Compared(static (value, field) => value with { PreviewBytes = field }, Gen.Long))).ThrowsNothing();
    }

    /// <summary>Verifies a queued request is equal to another exactly when its key and its stamp are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task QueuedRequest_EqualityCountsKeyAndStamp() =>
        await Assert.That(static () => Gen.Select(Keys, Gen.Long, static (key, stamp) => new QueuedRequest(key, stamp)).Equality(static fields => fields
            .Compared(static (value, field) => value with { Key = field }, Keys)
            .Compared(static (value, field) => value with { Stamp = field }, Gen.Long))).ThrowsNothing();

    /// <summary>Verifies a frame places a box in the window by adding its offsets, and keeps the box's size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBox_IsPlacedInTheWindowByTheFramesOffsets()
    {
        var checkedCases = 0;
        Gen.Select(Rects, Gen.Double, Gen.Double).Sample(
            (box, offsetX, offsetY) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var frame = default(SheetFrame) with { OffsetX = offsetX, OffsetY = offsetY };
                var placed = frame.ToWindow(box);
                return placed == box with { X = box.X + offsetX, Y = box.Y + offsetY };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a preview key is the key of a whole sheet, with no tile place, and every other key with a column is no preview.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task PreviewKey_IsAWholeSheet()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Int, Gen.Int, Keys).Sample(
            (source, sheet, tone, key) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var preview = TileKey.Preview(source, sheet, tone);
                return preview.IsPreview
                    && preview == new TileKey(source, sheet, 0, tone, -1, -1)
                    && key.IsPreview == key.Column < 0
                    && preview.Equals(preview)
                    && preview.GetHashCode() == TileKey.Preview(source, sheet, tone).GetHashCode();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
