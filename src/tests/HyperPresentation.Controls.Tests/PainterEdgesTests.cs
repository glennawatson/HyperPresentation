// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the painters' hit tests and drawing at their edges: no room to move, points past the last cell, disabled and dark looks.</summary>
public sealed class PainterEdgesTests
{
    /// <summary>The frame's side.</summary>
    private const int Side = 700;

    /// <summary>A height much taller than a calendar needs.</summary>
    private const int Tall = 2000;

    /// <summary>How far in from a box's far edge a pixel is read, past its outline.</summary>
    private const int InsideEdge = 4;

    /// <summary>Three segments.</summary>
    private const int Segments = 3;

    /// <summary>Verifies that the scrim over a dialog is darker on a dark scheme.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scrim_IsStrongerOnADarkScheme()
    {
        var light = Shades.Scrim(SoftPalettes.Light);
        var dark = Shades.Scrim(SoftPalettes.Dark);

        await Assert.That(ColorMath.AlphaOf(dark)).IsGreaterThan(ColorMath.AlphaOf(light));
    }

    /// <summary>Verifies that a glyph in a box lower than an icon shrinks into the box, rather than being drawn over what is above and below it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GlyphIn_ALowBox_StaysInsideIt()
    {
        const int Top = 40;
        const int Low = 6;
        using var frame = new CpuFrame(Side, Side);
        using (var pass = frame.Backend.BeginFrame())
        {
            ButtonPainter.GlyphIn(pass, TestLook.For(frame.Shapes), new(0, Top, Side, Low), Shapes.GlyphKind.Plus, uint.MaxValue);
        }

        var inside = 0;
        var outside = 0;
        for (var y = 0; y < Top + Top; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                var marked = frame.Pixel(x, y) != 0 ? 1 : 0;
                var within = y is >= Top - 1 and <= Top + Low;
                inside += within ? marked : 0;
                outside += within ? 0 : marked;
            }
        }

        await Assert.That(inside).IsGreaterThan(0);
        await Assert.That(outside).IsEqualTo(0);
    }

    /// <summary>Verifies that a point in a tall calendar below its last week is on no day.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CellAt_BelowTheLastWeek_IsNoDay()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);

        var cell = CalendarPainter.CellAt(look, new(0, 0, Side, Tall), 1, Tall - 1);

        await Assert.That(cell).IsEqualTo(-1);
    }

    /// <summary>Verifies the segment under a point: none with no segments or outside, and the last for the right edge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SegmentAt_FindsTheSegmentInside()
    {
        var bounds = new LayoutRect(Side, 0, Side, Side);

        await Assert.That(SegmentPainter.SegmentAt(bounds, 0, Side + 1)).IsEqualTo(-1);
        await Assert.That(SegmentPainter.SegmentAt(bounds, Segments, 0)).IsEqualTo(-1);
        await Assert.That(SegmentPainter.SegmentAt(bounds, Segments, Side + Side)).IsEqualTo(-1);
        await Assert.That(SegmentPainter.SegmentAt(bounds, Segments, Side + Side - 1)).IsEqualTo(Segments - 1);
    }

    /// <summary>
    /// Verifies that measuring and drawing segments with no look is refused with an argument error, as every other painter does;
    /// the fuzz tests found it threw a null reference error.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Segments_WithoutALook_AreRefused()
    {
        using var frame = new CpuFrame(Segments, Segments);
        using var pass = frame.Backend.BeginFrame();
        string[] items = ["a", "b"];

        await Assert.That(() => SegmentPainter.Measure(null!, items)).Throws<ArgumentNullException>();
        await Assert.That(() => SegmentPainter.Draw(pass, null!, new(0, 0, Segments, Segments), items, 0, 0, ControlState.None)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a slider no longer than its handle reads every point as its start, either way round.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FractionAt_WithNoTravel_IsTheStart()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var handle = look.Metrics.HandleSize;
        var bounds = new LayoutRect(0, 0, handle, handle);

        await Assert.That(SliderPainter.FractionAt(look, bounds, handle)).IsEqualTo(0);
        await Assert.That(SliderPainter.FractionAt(look, bounds, 0, 0, true)).IsEqualTo(0);
    }

    /// <summary>Verifies that a disabled vertical slider, an icon-only tool button, and a disabled and an enabled list with a hovered row all draw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_DisabledAndIconOnly_Paints()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var box = new LayoutRect(0, 0, Side >> 1, Side >> 1);
        using (var pass = frame.Backend.BeginFrame())
        {
            SliderPainter.Draw(pass, look, box, 1, ControlState.Disabled, true, 0);
            ToolButtonPainter.Draw(pass, look, box, GlyphKind.Check, string.Empty, ControlState.None);
            ListPainter.Draw(pass, look, box, new(["a", "b"], 0, 1, 0), ControlState.Disabled, default);
            ListPainter.Draw(pass, look, box with { Y = Side >> 1 }, new(["a", "b"], 0, 1, 0), ControlState.None, default);
        }

        await Assert.That(frame.Backend.FramePixels.ToArray().Any(static value => value != 0)).IsTrue();
    }

    /// <summary>Verifies that a tool button with an app icon and no label centres the icon, and one with a label puts it first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Draw_AppIcon_CentresWithoutALabel()
    {
        using var frame = new CpuFrame(Side, Side);
        var look = TestLook.For(frame.Shapes);
        var bare = new Elements.ToolButton { Icon = new PaintedIcon(), Text = "Save", ShowText = false, ElementState = { Bounds = new(0, 0, Side, Side >> 1) } };
        var labelled = new Elements.ToolButton { Icon = new PaintedIcon(), Text = "Save", ShowText = true, ElementState = { Bounds = new(0, Side >> 1, Side, Side >> 1) } };
        using (var pass = frame.Backend.BeginFrame())
        {
            ToolButtonPainter.Draw(pass, look, bare, ControlState.None);
            ToolButtonPainter.Draw(pass, look, labelled, ControlState.None);
        }

        await Assert.That(frame.Pixel(Side >> 1, Side >> 2)).IsNotEqualTo(frame.Pixel(1, Side >> 2));
        await Assert.That(frame.Pixel(look.Metrics.Padding + 1, (Side >> 1) + (Side >> 2))).IsNotEqualTo(frame.Pixel(Side - InsideEdge, (Side >> 1) + (Side >> 2)));
    }
}
