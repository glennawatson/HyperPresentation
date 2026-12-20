// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how sheet views are drawn: papers, previews, tiles, the stand-in while new tiles render, the overlay, bars and the focus ring.</summary>
public sealed class ElementSheetPainterTests
{
    /// <summary>The sheets of most tests.</summary>
    private const int Sheets = 8;

    /// <summary>A paper colour, as 0xRRGGBB.</summary>
    private const uint NightPaper = 0x202830;

    /// <summary>An ink colour, as 0xRRGGBB.</summary>
    private const uint NightInk = 0xE0D8C0;

    /// <summary>The opaque bit of a colour.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>A zoom above the default, so the sharp tiles differ from those drawn at one.</summary>
    private const double Zoomed = 1.5;

    /// <summary>The milliseconds of an easing step.</summary>
    private const int EaseStepMilliseconds = 40;

    /// <summary>A coordinate far from any view.</summary>
    private const double Far = 100_000;

    /// <summary>Half, to find the middle of a box.</summary>
    private const double Half = 0.5;

    /// <summary>Verifies that with no renderer the sheets in view are drawn as paper in the tone's colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutARenderer_DrawsPaper()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var plain = CentreOfSheet(fixture, 0);
        view.Tone = new(NightPaper, NightInk);
        fixture.Paint();

        await Assert.That(fixture.Frame.Pixel(plain.X, plain.Y)).IsEqualTo(Opaque | NightPaper);
    }

    /// <summary>Verifies that with no source, or a disposed one, only the backdrop is drawn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithoutASource_DrawsOnlyTheBackdrop()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var centre = CentreOfSheet(fixture, 0);
        fixture.Source.MarkDisposed();
        fixture.Paint();
        var disposed = fixture.Frame.Pixel(centre.X, centre.Y);
        fixture.View.Source = null;
        fixture.Paint();

        await Assert.That(disposed).IsNotEqualTo(Opaque | 0xFFFFFF);
        await Assert.That(fixture.Frame.Pixel(centre.X, centre.Y)).IsEqualTo(disposed);
    }

    /// <summary>Verifies that tiles arrive and are drawn in the tone's colours, with the overlay painted over each sheet in view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithARenderer_DrawsToneTilesAndTheOverlay()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var overlay = new RecordingOverlay();
        view.Overlay = overlay;
        var tone = new SheetTone(NightPaper, NightInk);
        var expected = BitConverter.GetBytes(ScriptedSource.Ink);
        tone.Apply(expected);
        view.Tone = tone;
        var centre = CentreOfSheet(fixture, 0);

        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == BitConverter.ToUInt32(expected));

        await Assert.That(drawn).IsTrue();
        await Assert.That(overlay.Painted).Contains(0);
    }

    /// <summary>Verifies that each kind of mark is drawn over its own sheet only, and an empty mark is drawn nowhere.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Marks_AreDrawnOverTheirSheetOnly()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var centre = CentreOfSheet(fixture, 0);
        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == ScriptedSource.Ink);
        var size = fixture.Source.SizeOf(0);
        var plain = fixture.Frame.Pixel(centre.X, centre.Y);
        var pixels = new List<uint>();
        SheetMark[][] cases =
        [
            [new(1, 0, 0, size.Width, size.Height, SheetMarkKind.Found)],
            [new(0, 0, 0, 0, size.Height, SheetMarkKind.Found)],
            [new(0, 0, 0, size.Width, size.Height, SheetMarkKind.Found)],
            [new(0, 0, 0, size.Width, size.Height, SheetMarkKind.Current)],
            [new(0, 0, 0, size.Width, size.Height, SheetMarkKind.Outline)],
        ];
        foreach (var marks in cases)
        {
            view.Marks = marks;
            fixture.Paint();
            pixels.Add(fixture.Frame.Pixel(centre.X, centre.Y));
        }

        view.Marks = null!;

        await Assert.That(drawn).IsTrue();
        await Assert.That(view.Marks).IsEmpty();
        await Assert.That(pixels[0]).IsEqualTo(plain);
        await Assert.That(pixels[1]).IsEqualTo(plain);
        await Assert.That(pixels[2]).IsNotEqualTo(plain);
        await Assert.That(pixels[3]).IsNotEqualTo(plain);
        await Assert.That(pixels[3]).IsNotEqualTo(pixels[2]);
        await Assert.That(pixels[4]).IsEqualTo(plain);
    }

    /// <summary>Verifies that the edge of the match in hand goes round it, so a word no taller than the edge can still be read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentMark_HasItsEdgeOutside()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var centre = CentreOfSheet(fixture, 0);
        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == ScriptedSource.Ink);
        var size = fixture.Source.SizeOf(0);
        const int Away = 20;
        var half = size.Height * Half;

        view.Marks = [new(0, 0, half, size.Width, half, SheetMarkKind.Current)];
        fixture.Paint();
        var above = fixture.Frame.Pixel(centre.X, centre.Y - 1);
        var within = fixture.Frame.Pixel(centre.X, centre.Y + 1);
        var middle = fixture.Frame.Pixel(centre.X, centre.Y + Away);

        await Assert.That(drawn).IsTrue();
        await Assert.That(above).IsNotEqualTo(within);
        await Assert.That(within).IsEqualTo(middle);
    }

    /// <summary>Verifies a mark of a kind this version does not know is drawn as an outline, which leaves the middle of the sheet as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AMarkOfAnUnknownKind_IsDrawnAsAnOutline()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var centre = CentreOfSheet(fixture, 0);
        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == ScriptedSource.Ink);
        var size = fixture.Source.SizeOf(0);
        var plain = fixture.Frame.Pixel(centre.X, centre.Y);

        view.Marks = [new(0, 0, 0, size.Width, size.Height, (SheetMarkKind)(-1))];
        fixture.Paint();
        var marked = fixture.Frame.Pixel(centre.X, centre.Y);
        view.Marks = null!;

        await Assert.That(drawn).IsTrue();
        await Assert.That(marked).IsEqualTo(plain);
    }

    /// <summary>Verifies a caret is drawn on its own sheet, with no width needed, and is drawn nowhere with no height.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Caret_IsDrawnWithNoWidthOnItsOwnSheet()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var centre = CentreOfSheet(fixture, 0);
        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == ScriptedSource.Ink);
        var size = fixture.Source.SizeOf(0);
        var plain = fixture.Frame.Pixel(centre.X, centre.Y);
        var pixels = new List<uint>();
        SheetMark[][] cases =
        [
            [new(0, size.Width / (1 + 1), 0, 0, size.Height, SheetMarkKind.Caret)],
            [new(1, size.Width / (1 + 1), 0, 0, size.Height, SheetMarkKind.Caret)],
            [new(0, size.Width / (1 + 1), 0, 0, 0, SheetMarkKind.Caret)],
        ];
        foreach (var marks in cases)
        {
            view.Marks = marks;
            fixture.Paint();
            pixels.Add(fixture.Frame.Pixel(centre.X, centre.Y));
        }

        view.Marks = null!;

        await Assert.That(drawn).IsTrue();
        await Assert.That(pixels[0]).IsNotEqualTo(plain);
        await Assert.That(pixels[1]).IsEqualTo(plain);
        await Assert.That(pixels[1 + 1]).IsEqualTo(plain);
    }

    /// <summary>Verifies that sheets too small to need tiles are drawn from their previews, which are asked for and then kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SmallSheets_AreDrawnFromPreviews()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        fixture.View.Zoom = SheetView.MinZoom;
        fixture.Paint();
        var centre = CentreOfSheet(fixture, 0);

        var drawn = await fixture.PaintUntilAsync(() => fixture.Frame.Pixel(centre.X, centre.Y) == ScriptedSource.Ink);
        fixture.Paint();
        fixture.Paint();

        await Assert.That(drawn).IsTrue();
        await Assert.That(fixture.Renderer!.Cache.PreviewBytes).IsGreaterThan(0);
    }

    /// <summary>Verifies that while new tiles render, the last sharp scale is drawn stretched in their place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AfterAZoom_TheLastSharpScaleStandsIn()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var sharp = await fixture.PaintUntilAsync(() => view.FallbackScale > 0 && view.FrameComplete);
        fixture.Source.HoldRenders();

        view.Zoom = Zoomed;
        fixture.Paint();
        var stood = fixture.Frame.Pixel(SheetViewFixture.Side >> 1, SheetViewFixture.Side >> 1);
        var complete = view.FrameComplete;
        fixture.Source.Release();

        await Assert.That(sharp).IsTrue();
        await Assert.That(stood).IsEqualTo(ScriptedSource.Ink);
        await Assert.That(complete).IsFalse();
    }

    /// <summary>Verifies that no stand-in is drawn when the last sharp scale was too small to have tiles, and the view waits for the new tiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AfterAZoomFromSmallSheets_NoStandInIsDrawn()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        view.Zoom = SheetView.MinZoom;
        var small = await fixture.PaintUntilAsync(() => view.FallbackScale > 0);
        fixture.Source.HoldRenders();

        view.Zoom = 1;
        fixture.Paint();

        await Assert.That(small).IsTrue();
        await Assert.That(view.FrameComplete).IsFalse();
        fixture.Source.Release();
    }

    /// <summary>Verifies that a stand-in draws only the tiles of the last sharp scale that are cached, when the view has moved to sheets not drawn then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AStandIn_DrawsOnlyWhatIsCached()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        var sharp = await fixture.PaintUntilAsync(() => view.FallbackScale > 0 && view.FrameComplete);
        fixture.Source.HoldRenders();
        fixture.Host.Focus(view);

        view.Zoom = Zoomed;
        _ = fixture.Press(Key.End, KeyModifiers.None);
        fixture.Paint();

        await Assert.That(sharp).IsTrue();
        await Assert.That(view.FrameComplete).IsFalse();
        fixture.Source.Release();
    }

    /// <summary>Verifies that scrolling back up flips the direction look-ahead goes in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Scrolling_UpFlipsTheLookAheadDirection()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.End, KeyModifiers.None);
        fixture.Paint();
        var down = view.ScrollingDown;
        _ = fixture.Press(Key.Home, KeyModifiers.None);
        fixture.Paint();

        await Assert.That(down).IsTrue();
        await Assert.That(view.ScrollingDown).IsFalse();
    }

    /// <summary>Verifies that a frame that would ask for nothing new skips the look-ahead once the view has settled and the tiles are in.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ASettledView_SkipsTheLookAhead()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var view = fixture.View;

        var settled = await fixture.PaintUntilAsync(() => view.LookAheadSettled);
        fixture.Paint();

        await Assert.That(settled).IsTrue();
        await Assert.That(view.SkipLookAhead).IsTrue();
    }

    /// <summary>Verifies that a source that prepares neighbours has the sheets around the current one prepared while the view is settled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ASourceThatPreparesNeighbours_HasThemPrepared()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        fixture.Source.PreparesNeighboursNow = true;

        var prepared = await fixture.PaintUntilAsync(() => fixture.Source.Prepares > 1);

        await Assert.That(prepared).IsTrue();
    }

    /// <summary>Verifies that while a zoom eases, tiles are drawn but no new ones are asked for, and the host is told to keep animating.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WhileAZoomEases_TheHostKeepsAnimating()
    {
        using var fixture = new SheetViewFixture(Sheets, true);
        var clock = new HandClock();
        fixture.Host.Time = clock;
        _ = fixture.Wheel(1, KeyModifiers.Control);
        clock.Advance(TimeSpan.FromMilliseconds(EaseStepMilliseconds));

        fixture.Paint();

        await Assert.That(fixture.Host.IsAnimating).IsTrue();
        await Assert.That(fixture.View.Ease.IsRunning).IsTrue();
    }

    /// <summary>Verifies that a view clipped out entirely by its container draws nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AClippedOutView_DrawsNothing()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var centre = CentreOfSheet(fixture, 0);
        fixture.Paint();
        var before = fixture.Frame.Pixel(centre.X, centre.Y);
        fixture.Host.Clip = new(Far, Far, 1, 1);
        using (var pass = fixture.Frame.Backend.BeginFrame())
        {
            ElementSheetPainter.Draw(pass, fixture.Host, fixture.View, ControlState.None);
        }

        await Assert.That(fixture.Frame.Pixel(centre.X, centre.Y)).IsEqualTo(before);
    }

    /// <summary>Verifies that a focused view shows its focus ring, and the scroll bars change when hovered or dragged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusAndBars_ChangeHowTheViewIsDrawn()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var bar = ElementSheets.BarDown(fixture.Host.Look, view);
        var barX = (int)(bar.X + (bar.Width * Half));
        var barY = (int)(bar.Y + (bar.Height * Half));
        var edgeY = (int)(view.Bounds.Y + (view.Bounds.Height * Half));
        fixture.Paint();
        var resting = fixture.Frame.Pixel(barX, barY);
        var unfocused = fixture.Frame.Pixel((int)view.Bounds.X, edgeY);

        _ = fixture.Move(barX, barY);
        fixture.Paint();
        var hovered = fixture.Frame.Pixel(barX, barY);
        fixture.Host.Focus(view);
        fixture.Paint();
        var focused = fixture.Frame.Pixel((int)view.Bounds.X, edgeY);
        _ = fixture.Down(barX, barY);
        fixture.Paint();
        var pressed = fixture.Frame.Pixel(barX, barY);
        _ = fixture.Up(barX, barY);

        await Assert.That(hovered).IsNotEqualTo(resting);
        await Assert.That(pressed).IsNotEqualTo(resting);
        await Assert.That(focused).IsNotEqualTo(unfocused);
    }

    /// <summary>Finds the middle of a sheet's place in the window.</summary>
    /// <param name="fixture">The fixture holding the view.</param>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The point.</returns>
    private static ScreenPoint CentreOfSheet(SheetViewFixture fixture, int sheet)
    {
        var bounds = ElementSheets.PlaceOf(fixture.View, sheet).Bounds;
        return new((int)(bounds.X + (bounds.Width * Half)), (int)(bounds.Y + (bounds.Height * Half)));
    }

    /// <summary>A pixel position in the frame.</summary>
    /// <param name="X">The x.</param>
    /// <param name="Y">The y.</param>
    private readonly record struct ScreenPoint(int X, int Y);
}
