// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for the marks, the grid and the rulers of a sheet view, read from the pixels of the frames.</summary>
public sealed class SheetMarkPainterTests
{
    /// <summary>A colour no theme uses.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Where a mark starts, in sheet units, each way.</summary>
    private const int Start = 100;

    /// <summary>A mark's width and height, in sheet units.</summary>
    private const int Size = 100;

    /// <summary>The middle of the mark, each way.</summary>
    private const int Middle = Start + (Size / 2);

    /// <summary>Where a mark ends, each way.</summary>
    private const int End = Start + Size;

    /// <summary>Half of a length.</summary>
    private const double Half = 0.5;

    /// <summary>A share of a line just inside its end.</summary>
    private const double NearEnd = 0.05;

    /// <summary>A few pixels inside an edge.</summary>
    private const int Inside = 4;

    /// <summary>A quarter of the way along a mark.</summary>
    private const int Quarter = Start + (Size / 4);

    /// <summary>A place outside the mark.</summary>
    private const int Outside = 60;

    /// <summary>A line's thickness.</summary>
    private const double Thick = 4;

    /// <summary>The height of a low mark.</summary>
    private const double Low = 25;

    /// <summary>The pictures of two marks.</summary>
    private const int TwoPictures = 2;

    /// <summary>The sheet units between grid lines and ruler labels.</summary>
    private const double Interval = 72;

    /// <summary>The steps between ruler labels.</summary>
    private const int Divisions = 4;

    /// <summary>Steps that run together at full zoom.</summary>
    private const int TooFine = 1000;

    /// <summary>The widest way across an ellipse's edge, in units, on its diagonal from the middle.</summary>
    private const int Diagonal = 35;

    /// <summary>One red pixel as blue, green, red and alpha.</summary>
    private static readonly byte[] RedPixel = [0, 0, byte.MaxValue, byte.MaxValue];

    /// <summary>Verifies that a line reaches from its corner to the one across, whichever way it runs, and leaves the rest alone.</summary>
    /// <param name="width">How far across it goes.</param>
    /// <param name="height">How far down.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Size, Size)]
    [Arguments(-Size, Size)]
    [Arguments(Size, -Size)]
    [Arguments(Size, 0)]
    [Arguments(0, Size)]
    [Arguments(Size, Size / 4)]
    [Arguments(Size / 4, -Size)]
    public async Task Line_RunsBetweenItsEnds(int width, int height)
    {
        using var fixture = Painted([new(0, End, End, width, height, SheetMarkKind.Line) { Color = Red, Thickness = Thick }]);

        using (Assert.Multiple())
        {
            await Assert.That(IsRed(fixture, End + (width * NearEnd), End + (height * NearEnd))).IsTrue();
            await Assert.That(IsRed(fixture, End + (width * Half), End + (height * Half))).IsTrue();
            await Assert.That(IsRed(fixture, End + (width * (1 - NearEnd)), End + (height * (1 - NearEnd)))).IsTrue();
            await Assert.That(IsRed(fixture, End + (height * Half) + Thick + Thick, End - (width * Half) - Thick - Thick)).IsFalse();
        }
    }

    /// <summary>Verifies that an ellipse's edge passes the middles of its sides and not its corners or its middle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ellipse_TouchesItsSides()
    {
        using var fixture = Painted([Mark(SheetMarkKind.Ellipse)]);

        using (Assert.Multiple())
        {
            await Assert.That(IsRed(fixture, Middle, Start)).IsTrue();
            await Assert.That(IsRed(fixture, End, Middle)).IsTrue();
            await Assert.That(IsRed(fixture, Middle - Diagonal, Middle - Diagonal)).IsTrue();
            await Assert.That(IsRed(fixture, Start, Start)).IsFalse();
            await Assert.That(IsRed(fixture, Middle, Middle)).IsFalse();
        }
    }

    /// <summary>Verifies that a mark with grips has its edge, and a grip at each corner and side that its inside does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handles_HaveAnEdgeAndGrips()
    {
        using var plain = Painted([Mark(SheetMarkKind.Outline)]);
        using var handles = Painted([Mark(SheetMarkKind.Handles)]);

        using (Assert.Multiple())
        {
            await Assert.That(IsRed(plain, Quarter, Start)).IsTrue();
            await Assert.That(IsRed(handles, Quarter, Start)).IsTrue();
            await Assert.That(Colour(handles, End, End)).IsNotEqualTo(Colour(plain, End, End));
            await Assert.That(Colour(handles, Start, Middle)).IsNotEqualTo(Colour(plain, Start, Middle));
            await Assert.That(Colour(handles, Middle, Middle)).IsEqualTo(Colour(plain, Middle, Middle));
        }
    }

    /// <summary>Verifies that an underline, a fill and a caret colour what they should and no more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FlatMarks_ColourTheirPart()
    {
        using var under = Painted([Mark(SheetMarkKind.Underline)]);
        using var fill = Painted([Mark(SheetMarkKind.Fill)]);
        using var caret = Painted([Mark(SheetMarkKind.Caret) with { Width = 0 }]);

        using (Assert.Multiple())
        {
            await Assert.That(IsRed(under, Middle, End - 1)).IsTrue();
            await Assert.That(IsRed(under, Middle, Middle)).IsFalse();
            await Assert.That(IsRed(fill, Middle, Middle)).IsTrue();
            await Assert.That(IsRed(fill, Outside, Middle)).IsFalse();
            await Assert.That(IsRed(caret, Start + 1, Middle)).IsTrue();
            await Assert.That(IsRed(caret, Middle, Middle)).IsFalse();
        }
    }

    /// <summary>Verifies that a surround covers the sheet on every side of the mark and leaves the mark clear, wherever it reaches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Surround_CoversTheRest()
    {
        using var bare = Painted([]);
        using var dimmed = Painted([new(0, Start, Start, Size, Size, SheetMarkKind.Surround)]);
        using var elsewhere = Painted([new(1, Start, Start, Size, Size, SheetMarkKind.Surround)]);
        using var own = Painted([new(0, -Start, Start, TooFine, Size, SheetMarkKind.Surround) { Color = Red }]);

        using (Assert.Multiple())
        {
            await Assert.That(Colour(dimmed, Middle, Middle)).IsEqualTo(Colour(bare, Middle, Middle));
            await Assert.That(Colour(dimmed, Outside, Middle)).IsNotEqualTo(Colour(bare, Outside, Middle));
            await Assert.That(Colour(dimmed, End + Size, Middle)).IsNotEqualTo(Colour(bare, End + Size, Middle));
            await Assert.That(Colour(dimmed, Middle, Outside)).IsNotEqualTo(Colour(bare, Middle, Outside));
            await Assert.That(Colour(dimmed, Middle, End + Size)).IsNotEqualTo(Colour(bare, Middle, End + Size));
            await Assert.That(Colour(elsewhere, Middle, Middle)).IsNotEqualTo(Colour(bare, Middle, Middle));
            await Assert.That(IsRed(own, Outside, Outside)).IsTrue();
            await Assert.That(IsRed(own, Outside, Middle)).IsFalse();
        }
    }

    /// <summary>Verifies that a label draws its box at its corner, and that a mark with nothing to draw draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Label_ShowsItsText()
    {
        using var bare = Painted([]);
        using var label = Painted([new(0, Start, Start, 0, 0, SheetMarkKind.Label) { Text = "12.5 mm" }]);
        using var nothing = Painted(
        [
            new(0, Start, Start, 0, 0, SheetMarkKind.Label),
            new(0, Start, Start, double.NaN, Size, SheetMarkKind.Line) { Color = Red },
            new(0, Start, Start, 0, Size, SheetMarkKind.Fill) { Color = Red },
            new(1, Start, Start, Size, Size, SheetMarkKind.Fill) { Color = Red },
        ]);

        await Assert.That(Colour(label, Start + Inside, Start + Inside)).IsNotEqualTo(Colour(bare, Start + Inside, Start + Inside));
        await Assert.That(Colour(nothing, Start + Inside, Start + Inside)).IsEqualTo(Colour(bare, Start + Inside, Start + Inside));
    }

    /// <summary>Verifies that a text grows with its mark and is drawn in the mark's colour, or in the window's when it has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_IsAsTallAsItsMark()
    {
        var mark = Mark(SheetMarkKind.Text) with { Text = "HHHH" };
        using var tall = Painted([mark]);
        using var low = Painted([mark with { Height = Low }]);
        using var plain = Painted([mark with { Color = 0 }]);
        using var bare = Painted([]);
        using var nothing = Painted([mark with { Text = string.Empty }, mark with { Height = 0 }]);

        using (Assert.Multiple())
        {
            await Assert.That(RowsChanged(tall, bare)).IsGreaterThan(RowsChanged(low, bare) + RowsChanged(low, bare));
            await Assert.That(RowsChanged(low, bare)).IsGreaterThan(0);
            await Assert.That(RowsChanged(plain, bare)).IsEqualTo(RowsChanged(tall, bare));
            await Assert.That(RowsChanged(plain, tall)).IsGreaterThan(0);
            await Assert.That(RowsChanged(nothing, bare)).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a picture fills its mark, goes to the backend once, and is let go when no mark shows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Picture_FillsItsMarkAndIsLetGo()
    {
        var red = new ImagePixels(1, 1, RedPixel);
        var mark = Mark(SheetMarkKind.Picture) with { Picture = red };
        using var fixture = Painted([mark, Mark(SheetMarkKind.Picture), mark with { Width = 0 }]);
        var view = fixture.View;
        var corner = IsRed(fixture, Start + Inside, Start + Inside);
        var far = IsRed(fixture, End - Inside, End - Inside);
        var held = view.Pictures[0].Surface;
        var kept = view.Pictures.Count;

        view.Marks = [mark with { X = 0 }];
        fixture.Paint();
        var moved = ReferenceEquals(view.Pictures[0].Surface, held);
        view.Pictures[0] = view.Pictures[0] with { Maker = new FakeSurfaceFactory(static (_, _) => throw new InvalidOperationException("Not asked for.")) };
        view.Marks = [mark with { X = 1 }, mark with { Picture = new(1, 1, red.Bgra) }];
        fixture.Paint();
        var remade = !ReferenceEquals(view.Pictures[0].Surface, held);
        var both = view.Pictures.Count;
        view.Marks = [mark];
        var one = view.Pictures.Count;
        view.Marks = [];

        using (Assert.Multiple())
        {
            await Assert.That(corner).IsTrue();
            await Assert.That(far).IsTrue();
            await Assert.That(kept).IsEqualTo(1);
            await Assert.That(moved).IsTrue();
            await Assert.That(remade).IsTrue();
            await Assert.That(both).IsEqualTo(TwoPictures);
            await Assert.That(one).IsEqualTo(1);
            await Assert.That(view.Pictures).IsEmpty();
        }
    }

    /// <summary>Verifies that the grid's lines are drawn at each step and not between, and none when they would run together.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Grid_DrawsALineEachStep()
    {
        using var bare = Painted([]);
        using var grid = Painted([]);
        grid.View.GridSpacing = Interval;
        grid.Paint();
        using var fine = Painted([]);
        fine.View.GridSpacing = 1 / Interval;
        fine.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(Colour(grid, Interval + Interval, Start)).IsNotEqualTo(Colour(bare, Interval + Interval, Start));
            await Assert.That(Colour(grid, Start, Interval + Interval)).IsNotEqualTo(Colour(bare, Start, Interval + Interval));
            await Assert.That(Colour(grid, Start, Start)).IsEqualTo(Colour(bare, Start, Start));
            await Assert.That(Colour(fine, Start, Start)).IsEqualTo(Colour(bare, Start, Start));
        }
    }

    /// <summary>Verifies that the rulers cover the top and left edges, that their ticks move with the sheet, and that steps too fine to see are left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Ruler_MeasuresFromTheSheet()
    {
        using var fixture = Painted([]);
        var view = fixture.View;
        view.Ruler = new(Interval, Divisions, ["0", "1 in"]);
        fixture.Paint();
        var across = Ticks(fixture, true);
        var down = Ticks(fixture, false);
        _ = ElementSheets.ScrollBy(view, 0, Start);
        fixture.Paint();
        var scrolled = Ticks(fixture, false);
        view.Ruler = view.Ruler with { Divisions = TooFine };
        fixture.Paint();
        var coarse = Ticks(fixture, true);
        view.Ruler = view.Ruler with { Divisions = 0 };
        fixture.Paint();
        var unusable = Ticks(fixture, true);
        view.Ruler = new(0, 1, []);
        fixture.Paint();
        var empty = Ticks(fixture, true);
        view.Ruler = new(double.PositiveInfinity, 1, []);
        fixture.Paint();
        var endless = Ticks(fixture, true);

        using (Assert.Multiple())
        {
            await Assert.That(across).Count().IsGreaterThan(Divisions);
            await Assert.That(down).Count().IsGreaterThan(Divisions);
            await Assert.That(scrolled.SequenceEqual(down)).IsFalse();
            await Assert.That(coarse.Count).IsLessThan(across.Count);
            await Assert.That(unusable).IsEmpty();
            await Assert.That(empty).IsEmpty();
            await Assert.That(endless).IsEmpty();
        }
    }

    /// <summary>Finds the ticks of a ruler: the places just inside its edge whose colour is not the ruler's own.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="isAcross">Whether to read the ruler along the top and not the one down the side.</param>
    /// <returns>The places; none without a ruler, where there is only the space around the sheets.</returns>
    private static List<int> Ticks(SheetViewFixture fixture, bool isAcross)
    {
        var inside = fixture.Host.Look.Metrics.RowHeight - Inside;
        var ruler = fixture.Host.Look.Palette.Window.Background;
        var ticks = new List<int>();
        if (fixture.Frame.Pixel(1, 1) != ruler)
        {
            return ticks;
        }

        for (var at = inside + Inside + 1; at < SheetViewFixture.Side - inside; at++)
        {
            if ((isAcross ? fixture.Frame.Pixel(at, inside) : fixture.Frame.Pixel(inside, at)) != ruler)
            {
                ticks.Add(at);
            }
        }

        return ticks;
    }

    /// <summary>Makes a red mark of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The mark.</returns>
    private static SheetMark Mark(SheetMarkKind kind) => new(0, Start, Start, Size, Size, kind) { Color = Red, Thickness = Thick };

    /// <summary>Draws a view of one sheet with marks.</summary>
    /// <param name="marks">The marks.</param>
    /// <returns>The fixture.</returns>
    private static SheetViewFixture Painted(SheetMark[] marks)
    {
        var fixture = new SheetViewFixture(1);
        fixture.View.Marks = marks;
        fixture.Paint();
        return fixture;
    }

    /// <summary>Gets the colour at a point of the sheet.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="x">The point's x, in sheet units.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The colour.</returns>
    private static uint Colour(SheetViewFixture fixture, double x, double y)
    {
        var at = ElementSheets.PlaceOf(fixture.View, 0).ToWindow(x, y);
        return fixture.Frame.Pixel((int)Math.Round(at.X), (int)Math.Round(at.Y));
    }

    /// <summary>Counts the rows of pixels that differ between two frames.</summary>
    /// <param name="fixture">The one frame.</param>
    /// <param name="other">The other.</param>
    /// <returns>The count.</returns>
    private static int RowsChanged(SheetViewFixture fixture, SheetViewFixture other)
    {
        var rows = 0;
        for (var y = 0; y < SheetViewFixture.Side; y++)
        {
            var x = 0;
            while (x < SheetViewFixture.Side && fixture.Frame.Pixel(x, y) == other.Frame.Pixel(x, y))
            {
                x++;
            }

            rows += x < SheetViewFixture.Side ? 1 : 0;
        }

        return rows;
    }

    /// <summary>Gets whether a point of the sheet is the marks' colour.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="x">The point's x, in sheet units.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsRed(SheetViewFixture fixture, double x, double y) => Colour(fixture, x, y) == Red;
}
