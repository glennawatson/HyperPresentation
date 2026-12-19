// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for showing sheets turned: where points, marks and pictures land, and what the source is asked for.</summary>
public sealed class SheetRotationsTests
{
    /// <summary>A colour no theme uses.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>Another colour no theme uses.</summary>
    private const uint Blue = 0xFF0000FF;

    /// <summary>The sheet's width, in its own units.</summary>
    private const float Wide = 300;

    /// <summary>The sheet's height.</summary>
    private const float Tall = 200;

    /// <summary>Where a mark starts across the sheet.</summary>
    private const double Across = 40;

    /// <summary>Where a mark starts down the sheet.</summary>
    private const double Down = 60;

    /// <summary>A mark's width.</summary>
    private const double Width = 80;

    /// <summary>A mark's height.</summary>
    private const double Height = 30;

    /// <summary>A little way inside an edge.</summary>
    private const double Inside = 2;

    /// <summary>A little way outside an edge.</summary>
    private const double Outside = 6;

    /// <summary>A line's thickness.</summary>
    private const double Thick = 4;

    /// <summary>Half of a length.</summary>
    private const double Half = 0.5;

    /// <summary>The sheets of a longer view.</summary>
    private const int Sheets = 4;

    /// <summary>How far down the view an area is put.</summary>
    private const double AreaShare = 1.0 / 3.0;

    /// <summary>How close two places must be, in sheet units.</summary>
    private const double Close = 0.01;

    /// <summary>How close two places on screen must be, in pixels, which the scroll is rounded to.</summary>
    private const double OnScreen = 1.5;

    /// <summary>Two pixels side by side: red on the left and blue on the right.</summary>
    private static readonly byte[] TwoPixels = [0, 0, byte.MaxValue, byte.MaxValue, byte.MaxValue, 0, 0, byte.MaxValue];

    /// <summary>Where the marks are.</summary>
    private static readonly LayoutRect Place = new(Across, Down, Width, Height);

    /// <summary>Verifies that the view swaps a sheet's sides for a quarter turn, and that a point goes to the window and comes back as itself.</summary>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <param name="left">Whether the sheet's own corner is on the left of the one shown.</param>
    /// <param name="top">Whether it is at the top.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetRotation.None, true, true)]
    [Arguments(SheetRotation.Clockwise, false, true)]
    [Arguments(SheetRotation.UpsideDown, false, false)]
    [Arguments(SheetRotation.CounterClockwise, true, false)]
    public async Task Points_GoToTheWindowAndBack(SheetRotation rotation, bool left, bool top)
    {
        using var fixture = Turned(rotation, []);
        var view = fixture.View;
        var place = ElementSheets.PlaceOf(view, 0);
        var sideways = rotation is SheetRotation.Clockwise or SheetRotation.CounterClockwise;

        var corner = place.ToWindow(0, 0);
        var at = place.ToWindow(Across, Down);
        var back = ElementSheets.PointAt(view, at.X, at.Y);
        var near = ElementSheets.PointNear(view, at.X, at.Y);

        using (Assert.Multiple())
        {
            await Assert.That(place.Bounds.Width > place.Bounds.Height).IsNotEqualTo(sideways);
            await Assert.That(corner.X).IsEqualTo(left ? place.Bounds.X : place.Bounds.Right);
            await Assert.That(corner.Y).IsEqualTo(top ? place.Bounds.Y : place.Bounds.Bottom);
            await Assert.That(back.Sheet).IsEqualTo(0);
            await Assert.That(back.X).IsEqualTo(Across).Within(Close);
            await Assert.That(back.Y).IsEqualTo(Down).Within(Close);
            await Assert.That(near).IsEqualTo(back);
        }
    }

    /// <summary>Verifies that every kind of mark covers the same part of the sheet however it is turned.</summary>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetRotation.None)]
    [Arguments(SheetRotation.Clockwise)]
    [Arguments(SheetRotation.UpsideDown)]
    [Arguments(SheetRotation.CounterClockwise)]
    public async Task Marks_StayOnTheirPartOfTheSheet(SheetRotation rotation)
    {
        using var fill = Turned(rotation, [Mark(SheetMarkKind.Fill)]);
        using var underline = Turned(rotation, [Mark(SheetMarkKind.Underline)]);
        using var line = Turned(rotation, [Mark(SheetMarkKind.Line)]);
        using var caret = Turned(rotation, [Mark(SheetMarkKind.Caret) with { Width = 0 }]);

        using (Assert.Multiple())
        {
            await Assert.That(Colour(fill, Across + Inside, Down + Inside)).IsEqualTo(Red);
            await Assert.That(Colour(fill, Across + Width - Inside, Down + Height - Inside)).IsEqualTo(Red);
            await Assert.That(Colour(fill, Across - Outside, Down)).IsNotEqualTo(Red);
            await Assert.That(Colour(fill, Across + Width + Outside, Down)).IsNotEqualTo(Red);
            await Assert.That(Colour(underline, Across + (Width * Half), Down + Height - 1)).IsEqualTo(Red);
            await Assert.That(Colour(underline, Across + (Width * Half), Down + Inside)).IsNotEqualTo(Red);
            await Assert.That(Colour(line, Across + (Width * Half), Down + (Height * Half))).IsEqualTo(Red);
            await Assert.That(Colour(line, Across + (Width * Half), Down + Inside)).IsNotEqualTo(Red);
            await Assert.That(RedNear(caret, Across, Down + (Height * Half))).IsTrue();
            await Assert.That(RedNear(caret, Across, Down + Height + Outside)).IsFalse();
        }
    }

    /// <summary>Verifies that text on a turned sheet is drawn level, inside the sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Text_IsDrawnLevel()
    {
        using var bare = Turned(SheetRotation.Clockwise, []);
        using var text = Turned(SheetRotation.Clockwise, [Mark(SheetMarkKind.Text) with { Text = "MMMM" }]);

        var changed = false;
        for (var step = 0; step < Width; step++)
        {
            changed |= Colour(bare, Across + step, Down + (Height * Half)) != Colour(text, Across + step, Down + (Height * Half));
        }

        await Assert.That(changed).IsTrue();
    }

    /// <summary>Verifies that a picture turns with its sheet, and is made again when the sheet is turned another way.</summary>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetRotation.Clockwise)]
    [Arguments(SheetRotation.UpsideDown)]
    [Arguments(SheetRotation.CounterClockwise)]
    public async Task Pictures_TurnWithTheSheet(SheetRotation rotation)
    {
        var picture = new ImagePixels(1 + 1, 1, TwoPixels);
        using var fixture = Turned(SheetRotation.None, [Mark(SheetMarkKind.Picture) with { Picture = picture }]);
        var level = fixture.View.Pictures[0].Surface;

        fixture.View.Rotation = rotation;
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(ReferenceEquals(fixture.View.Pictures[0].Surface, level)).IsFalse();
            await Assert.That(fixture.View.Pictures).Count().IsEqualTo(1);
            await Assert.That(Colour(fixture, Across + Inside, Down + (Height * Half))).IsEqualTo(Red);
            await Assert.That(Colour(fixture, Across + Width - Inside, Down + (Height * Half))).IsEqualTo(Blue);
        }
    }

    /// <summary>Verifies that the source is asked for turned tiles, that they are kept apart from the others, and that the sheet shown stays the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_AreAskedForTurned()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var asked = new ConcurrentBag<SheetRender>();
        fixture.Source.WhenRendering = asked.Add;
        fixture.View.CurrentSheet = 1;
        var level = await fixture.PaintUntilAsync(() => fixture.View.FrameComplete);
        asked.Clear();

        fixture.View.Rotation = SheetRotation.Clockwise;
        var turned = await fixture.PaintUntilAsync(() => fixture.View.FrameComplete && !asked.IsEmpty);

        using (Assert.Multiple())
        {
            await Assert.That(level).IsTrue();
            await Assert.That(turned).IsTrue();
            await Assert.That(asked.Any(static render => render.Rotation == SheetRotation.Clockwise)).IsTrue();
            await Assert.That(fixture.View.CurrentSheet).IsEqualTo(1);
            await Assert.That(fixture.View.Layout.SizeOf(0)).IsEqualTo(new(fixture.Source.SizeOf(0).Height, fixture.Source.SizeOf(0).Width));
        }
    }

    /// <summary>Verifies that going to a place, showing a point and filling the view with an area all find it on a turned sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Places_AreFoundOnATurnedSheet()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var area = new SheetArea(1, Across, Down, Width, Height);
        view.Rotation = SheetRotation.CounterClockwise;
        view.Goal = new(1, default) { Area = area };
        fixture.Paint();
        var third = ElementSheets.PlaceOf(view, 1).ToWindow(Place);

        ElementSheets.FillWith(fixture.Host.Look, view, area);
        fixture.Paint();
        var filled = ElementSheets.PlaceOf(view, 1).ToWindow(Place);
        ElementSheets.Reveal(fixture.Host, view, new(0, Across, Down));
        var shown = ElementSheets.PlaceOf(view, 0).ToWindow(Across, Down);

        using (Assert.Multiple())
        {
            await Assert.That(third.Y).IsEqualTo(SheetViewFixture.Side * AreaShare).Within(OnScreen);
            await Assert.That(filled.Height).IsEqualTo(SheetViewFixture.Side).Within(OnScreen);
            await Assert.That(filled.Width).IsLessThan(filled.Height);
            await Assert.That(filled.Y).IsEqualTo(0).Within(OnScreen);
            await Assert.That(shown.Y).IsBetween(0, SheetViewFixture.Side);
            await Assert.That(shown.X).IsBetween(0, SheetViewFixture.Side);
        }
    }

    /// <summary>Verifies that a grip has the shape of where it is on screen.</summary>
    /// <param name="grip">The grip.</param>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <param name="shown">The grip in the same place on screen.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetGrip.None, SheetRotation.Clockwise, SheetGrip.None)]
    [Arguments(SheetGrip.Top, SheetRotation.None, SheetGrip.Top)]
    [Arguments(SheetGrip.TopLeft, SheetRotation.Clockwise, SheetGrip.TopRight)]
    [Arguments(SheetGrip.Left, SheetRotation.Clockwise, SheetGrip.Top)]
    [Arguments(SheetGrip.TopLeft, SheetRotation.UpsideDown, SheetGrip.BottomRight)]
    [Arguments(SheetGrip.Top, SheetRotation.CounterClockwise, SheetGrip.Left)]
    public async Task Grips_FollowTheSheetRound(SheetGrip grip, SheetRotation rotation, SheetGrip shown) =>
        await Assert.That(SheetGrips.Turned(grip, rotation)).IsEqualTo(shown);

    /// <summary>Makes a red mark of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The mark.</returns>
    private static SheetMark Mark(SheetMarkKind kind) => new(0, Across, Down, Width, Height, kind) { Color = Red, Thickness = Thick };

    /// <summary>Draws a view of one sheet, turned.</summary>
    /// <param name="rotation">How it is turned.</param>
    /// <param name="marks">Its marks.</param>
    /// <returns>The fixture.</returns>
    private static SheetViewFixture Turned(SheetRotation rotation, SheetMark[] marks)
    {
        var fixture = new SheetViewFixture(1);
        fixture.Source.Size = new(Wide, Tall);
        fixture.View.Layout.Forget();
        fixture.View.Rotation = rotation;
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

    /// <summary>Gets whether a thin red line passes a point of the sheet.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="x">The point's x, in sheet units.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool RedNear(SheetViewFixture fixture, double x, double y)
    {
        for (var step = -Inside; step <= Inside; step += Half)
        {
            if (Colour(fixture, x + step, y) == Red)
            {
                return true;
            }
        }

        return false;
    }
}
