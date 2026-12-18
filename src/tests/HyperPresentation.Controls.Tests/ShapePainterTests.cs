// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks rounded boxes, glyphs and shadows drawn on the CPU backend.</summary>
public sealed class ShapePainterTests
{
    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>Opaque white.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>Opaque red.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Half-transparent black.</summary>
    private const uint Shade = 0x80000000;

    /// <summary>The frame's side.</summary>
    private const int FrameSide = 96;

    /// <summary>The box's left and top edge.</summary>
    private const int Edge = 16;

    /// <summary>The box's width.</summary>
    private const int BoxWidth = 48;

    /// <summary>The box's height.</summary>
    private const int BoxHeight = 32;

    /// <summary>The box's corner radius.</summary>
    private const int Radius = 8;

    /// <summary>The shadow's reach.</summary>
    private const int Reach = 12;

    /// <summary>One more tile than a cache keeps without trimming.</summary>
    private const int PastTheLimit = 1025;

    /// <summary>Gets the box the tests draw.</summary>
    private static LayoutRect Bounds => new(Edge, Edge, BoxWidth, BoxHeight);

    /// <summary>Gets the column through the middle of the box.</summary>
    private static int MiddleX => Edge + (BoxWidth >> 1);

    /// <summary>Gets the row through the middle of the box.</summary>
    private static int MiddleY => Edge + (BoxHeight >> 1);

    /// <summary>Verifies that a rounded box fills its middle, outlines its edges and leaves its corners clear.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Box_FillsOutlinesAndRoundsItsCorners()
    {
        using var frame = Draw(Black, static (pass, shapes) => ShapePainter.Box(pass, shapes, Bounds, Radius, White, Red, 1));

        await Assert.That(frame.Pixel(MiddleX, MiddleY)).IsEqualTo(White);
        await Assert.That(frame.Pixel(MiddleX, Edge)).IsEqualTo(Red);
        await Assert.That(frame.Pixel(Edge, MiddleY)).IsEqualTo(Red);
        await Assert.That(frame.Pixel(Edge, Edge)).IsEqualTo(Black);
        await Assert.That(frame.Pixel(Edge + BoxWidth - 1, Edge + BoxHeight - 1)).IsEqualTo(Black);
    }

    /// <summary>Verifies that a see-through fill is laid down once everywhere, so the bands and middle of a box match.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Box_TranslucentFill_IsEvenAcrossTheBox()
    {
        using var frame = Draw(White, static (pass, shapes) => ShapePainter.Fill(pass, shapes, Bounds, Radius, Shade));

        var middle = frame.Pixel(MiddleX, MiddleY);
        await Assert.That(middle).IsNotEqualTo(White);
        await Assert.That(frame.Pixel(MiddleX, Edge + 1)).IsEqualTo(middle);
        await Assert.That(frame.Pixel(Edge + 1, MiddleY)).IsEqualTo(middle);
        await Assert.That(frame.Pixel(MiddleX, Edge + BoxHeight - 1)).IsEqualTo(middle);
    }

    /// <summary>Verifies that drawing the same box again, even elsewhere, draws no new tiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Box_DrawnTwice_ReusesItsCorners()
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        for (var shift = 0; shift <= 1; shift++)
        {
            using var pass = frame.Backend.BeginFrame();
            pass.Clear(Black);
            ShapePainter.Box(pass, frame.Shapes, Bounds with { X = Edge + shift }, Radius, White, Red, 1);
        }

        await Assert.That(frame.Shapes.Count).IsEqualTo(Enum.GetValues<Corner>().Length);
    }

    /// <summary>
    /// Verifies a box and a glyph far bigger than any screen make tiles no bigger than the largest tile. The element fuzz tests
    /// found that a calendar or scroll bar sized to a huge element asked for corner tiles of gigabytes, and the test host was killed.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HugeShapes_MakeTilesNoBiggerThanTheLargest()
    {
        const int Huge = 1_000_000;
        const int Largest = 512;
        const int LargestStroke = 64;
        var huge = new LayoutRect(0, 0, Huge, Huge);
        using var frame = new CpuFrame(FrameSide, FrameSide);
        using (var pass = frame.Backend.BeginFrame())
        {
            ShapePainter.Box(pass, frame.Shapes, huge, int.MaxValue, White, 0, 0);
            ShapePainter.Glyph(pass, frame.Shapes, GlyphKind.Star, huge, White);
        }

        var tiles = frame.Shapes.Count;
        var corner = frame.Shapes.Corner(new(Largest, 0, White, 0, Corner.TopLeft));
        var glyph = frame.Shapes.Glyph(new(GlyphKind.Star, Largest, LargestStroke, White));

        await Assert.That(frame.Shapes.Count).IsEqualTo(tiles);
        await Assert.That(corner.Width).IsEqualTo(Largest);
        await Assert.That(glyph.Width).IsEqualTo(Largest);
    }

    /// <summary>Verifies that a glyph kind with no strokes, such as none or an undefined value, makes a transparent tile.</summary>
    /// <param name="kind">The glyph kind.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(GlyphKind.None)]
    [Arguments((GlyphKind)412)]
    public async Task Glyph_WithoutStrokes_DrawsNothing(GlyphKind kind)
    {
        // The element fuzz tests found that an undefined glyph read past the end of the stroke table.
        using var frame = Draw(Black, (pass, shapes) => pass.DrawSurface(shapes.Glyph(new(kind, BoxHeight, Radius >> 2, White)), Bounds, false));

        await Assert.That(frame.Pixel(MiddleX, MiddleY)).IsEqualTo(Black);
    }

    /// <summary>Verifies that a shadow piece of an undefined part is drawn as the bottom right corner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shadow_UndefinedPart_IsTheLastCorner()
    {
        const ShadowPart undefined = (ShadowPart)99;
        using var frame = new CpuFrame(FrameSide, FrameSide);

        var piece = frame.Shapes.Shadow(new(Reach, Radius, Shade, undefined));
        var corner = frame.Shapes.Shadow(new(Reach, Radius, Shade, ShadowPart.BottomRight));

        await Assert.That(piece.Width).IsEqualTo(corner.Width);
        await Assert.That(piece.Height).IsEqualTo(corner.Height);
    }

    /// <summary>Verifies that trimming never lets go of a tile the frame it ends placed, however many tiles that frame made.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_KeepsEveryTileTheEndedFrameUsed()
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var shapes = frame.Shapes;
        for (var color = 0U; color < PastTheLimit; color++)
        {
            _ = shapes.Glyph(new(GlyphKind.Dot, 1, 1, color));
        }

        var trimmed = shapes.Trim();

        await Assert.That(trimmed).IsFalse();
        await Assert.That(shapes.Count).IsEqualTo(PastTheLimit);
    }

    /// <summary>Verifies that once there are more tiles than any set of looks needs, a trim lets go of the ones the last frame did not use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_PastTheLimit_LetsGoTilesTheLastFrameDidNotUse()
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var shapes = frame.Shapes;
        for (var color = 0U; color < PastTheLimit; color++)
        {
            _ = shapes.Glyph(new(GlyphKind.Dot, 1, 1, color));
        }

        _ = shapes.Trim();
        var tile = shapes.Glyph(new(GlyphKind.Dot, 1, 1, 0));
        var trimmed = shapes.Trim();

        await Assert.That(trimmed).IsTrue();
        await Assert.That(shapes.Count).IsEqualTo(1);
        await Assert.That(shapes.Glyph(new(GlyphKind.Dot, 1, 1, 0))).IsSameReferenceAs(tile);
    }

    /// <summary>Verifies that tiles no frame asked for in a long while go first, so a look used lately stays even when the last frame did not place it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_PastTheLimit_LetsGoTheLongUnusedTilesFirst()
    {
        const int longAgo = 1000;
        const int lately = 20;
        const int now = 10;
        const int framesBetween = 100;
        const int framesLater = 30;
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var shapes = frame.Shapes;
        MakeTiles(shapes, 0, longAgo);
        Advance(shapes, framesBetween);
        MakeTiles(shapes, longAgo, lately);
        Advance(shapes, framesLater);
        MakeTiles(shapes, longAgo + lately, now);

        var trimmed = shapes.Trim();

        await Assert.That(trimmed).IsTrue();
        await Assert.That(shapes.Count).IsEqualTo(lately + now);
    }

    /// <summary>Verifies that trimming lets go of corners and shadow pieces as well as glyphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Trim_PastTheLimit_LetsGoCornersAndShadowsToo()
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var shapes = frame.Shapes;
        _ = shapes.Corner(new(Radius, 0, White, 0, Corner.TopLeft));
        _ = shapes.Shadow(new(Reach, Radius, Shade, ShadowPart.BottomRight));
        for (var color = 0U; color < PastTheLimit; color++)
        {
            _ = shapes.Glyph(new(GlyphKind.Dot, 1, 1, color));
        }

        _ = shapes.Trim();
        var trimmed = shapes.Trim();

        await Assert.That(trimmed).IsTrue();
        await Assert.That(shapes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a box with no radius is drawn square from rectangles alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Box_NoRadius_IsSquare()
    {
        using var frame = Draw(Black, static (pass, shapes) => ShapePainter.Box(pass, shapes, Bounds, 0, White, Red, 1));

        await Assert.That(frame.Pixel(Edge, Edge)).IsEqualTo(Red);
        await Assert.That(frame.Pixel(MiddleX, MiddleY)).IsEqualTo(White);
        await Assert.That(frame.Shapes.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a shadow darkens the window just below a box and fades out at its reach.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shadow_DarkensBelowAndFades()
    {
        using var frame = Draw(White, static (pass, shapes) => ShapePainter.Shadow(pass, shapes, Bounds, Radius, Reach, Shade));

        await Assert.That(frame.Pixel(MiddleX, Edge + BoxHeight + 1)).IsNotEqualTo(White);
        await Assert.That(frame.Pixel(MiddleX, Edge + BoxHeight + Reach + Reach)).IsEqualTo(White);
        await Assert.That(frame.Pixel(0, 0)).IsEqualTo(White);
    }

    /// <summary>Verifies that a check glyph puts ink on its stroke and none in its corners.</summary>
    /// <param name="x">A column on the tick's long stroke.</param>
    /// <param name="y">The row of the stroke in that column.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(48, 62)]
    [Arguments(40, 71)]
    public async Task Glyph_Check_InksItsStroke(int x, int y)
    {
        using var frame = Draw(White, static (pass, shapes) => ShapePainter.Glyph(pass, shapes, GlyphKind.Check, new(0, 0, FrameSide, FrameSide), Black));

        await Assert.That(frame.Pixel(x, y)).IsNotEqualTo(White);
        await Assert.That(frame.Pixel(1, 1)).IsEqualTo(White);
        await Assert.That(frame.Pixel(FrameSide - 1, FrameSide - 1)).IsEqualTo(White);
    }

    /// <summary>Verifies that boxes with nothing to show, glyphs that cannot be seen and shadows too small to draw leave the frame alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Nothing_ToShow_LeavesTheFrameAlone()
    {
        using var frame = Draw(White, static (pass, shapes) =>
        {
            ShapePainter.Box(pass, shapes, new(Edge, Edge, 0, 0), Radius, Black, Red, 1);
            ShapePainter.Box(pass, shapes, Bounds, Radius, 0, Red, 0);
            ShapePainter.Glyph(pass, shapes, GlyphKind.None, Bounds, Black);
            ShapePainter.Glyph(pass, shapes, GlyphKind.Check, Bounds, 0);
            ShapePainter.Glyph(pass, shapes, GlyphKind.Check, new(Edge, Edge, 0, 0), Black);
            ShapePainter.Shadow(pass, shapes, new(Edge, Edge, 0, 0), Radius, Reach, Shade);
            ShapePainter.Shadow(pass, shapes, Bounds, Radius, 0, Shade);
            ShapePainter.Shadow(pass, shapes, Bounds, Radius, Reach, 0);
        });

        await Assert.That(frame.Pixel(MiddleX, MiddleY)).IsEqualTo(White);
        await Assert.That(frame.Pixel(MiddleX, Edge + BoxHeight + 1)).IsEqualTo(White);
    }

    /// <summary>Verifies the outline and fill helpers, and a shadow round a box too narrow and too short for its straight strips.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OutlineFillAndSmallShadow_Draw()
    {
        using var frame = Draw(White, static (pass, shapes) =>
        {
            ShapePainter.Outline(pass, shapes, Bounds, Radius, Red, 1);
            ShapePainter.Fill(pass, shapes, new(Edge, Edge, 1, 1), Radius, Black);
            ShapePainter.Shadow(pass, shapes, new(Edge, Edge, Radius, Radius), Radius, Reach, Shade);
        });

        await Assert.That(frame.Pixel(MiddleX, Edge)).IsEqualTo(Red);
        await Assert.That(frame.Pixel(MiddleX, MiddleY)).IsEqualTo(White);
    }

    /// <summary>Makes glyph tiles of distinct colours in the current frame.</summary>
    /// <param name="shapes">The cache.</param>
    /// <param name="first">The first colour.</param>
    /// <param name="count">How many tiles.</param>
    private static void MakeTiles(ShapeCache shapes, int first, int count)
    {
        for (var color = first; color < first + count; color++)
        {
            _ = shapes.Glyph(new(GlyphKind.Dot, 1, 1, (uint)color));
        }
    }

    /// <summary>Ends frames that place nothing.</summary>
    /// <param name="shapes">The cache.</param>
    /// <param name="frames">How many frames.</param>
    private static void Advance(ShapeCache shapes, int frames)
    {
        for (var i = 0; i < frames; i++)
        {
            _ = shapes.Trim();
        }
    }

    /// <summary>Draws one frame.</summary>
    /// <param name="background">The colour the frame is cleared to.</param>
    /// <param name="draw">Draws into the frame.</param>
    /// <returns>The frame, to read back.</returns>
    private static CpuFrame Draw(uint background, Action<HyperPresentation.Windowing.Rendering.IFramePass, ShapeCache> draw)
    {
        var frame = new CpuFrame(FrameSide, FrameSide);
        using var pass = frame.Backend.BeginFrame();
        pass.Clear(background);
        draw(pass, frame.Shapes);
        return frame;
    }
}
