// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for a sheet view that shows one row at a time, and for one that scrolls by itself.</summary>
public sealed class SheetPagingTests
{
    /// <summary>The sheets of the source.</summary>
    private const int Sheets = 4;

    /// <summary>The last sheet.</summary>
    private const int LastSheet = Sheets - 1;

    /// <summary>A zoom at which a sheet fits in the view with room to spare.</summary>
    private const double Fits = 0.4;

    /// <summary>The part of a wheel notch a touchpad reports at a time.</summary>
    private const int TouchPart = WholeNotch / TouchParts;

    /// <summary>The wheel units of a notch.</summary>
    private const int WholeNotch = 120;

    /// <summary>The parts a touchpad reports a notch in.</summary>
    private const int TouchParts = 10;

    /// <summary>A scroll speed, in pixels a second.</summary>
    private const double Speed = 50;

    /// <summary>The most a scroll may differ from what it should be, in pixels.</summary>
    private const double Slack = 0.5;

    /// <summary>The keys that cross a sheet taller than the view.</summary>
    private const int MostPresses = 10;

    /// <summary>The time between two frames.</summary>
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(100);

    /// <summary>Verifies that only the sheet shown is in view at every place the keys stop, and that they turn both ways.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageKeys_TurnOneSheetAtATime()
    {
        using var fixture = Paged(Fits);
        var reached = new List<int>();
        using var watch = fixture.View.CurrentSheetChanged.SubscribeSafe(reached.Add);

        _ = fixture.Press(Key.PageDown, KeyModifiers.None);
        _ = fixture.Press(Key.Down, KeyModifiers.None);
        var alone = InView(fixture);
        _ = fixture.Press(Key.PageUp, KeyModifiers.None);
        _ = fixture.Press(Key.End, KeyModifiers.None);
        var pastEnd = fixture.Press(Key.PageDown, KeyModifiers.None);
        _ = fixture.Press(Key.Home, KeyModifiers.None);

        await Assert.That(reached).IsEquivalentTo([1, 1 + 1, 1, LastSheet, 0]);
        await Assert.That(alone).IsEqualTo(1);
        await Assert.That(pastEnd).IsFalse();
    }

    /// <summary>Verifies that a sheet taller than the view is read to its end before the next one shows, which starts at its top, and that going back shows the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TallSheet_IsReadThroughBeforeItTurns()
    {
        using var fixture = Paged(1);
        var view = fixture.View;
        var presses = 0;
        while (view.CurrentSheet == 0 && presses < MostPresses)
        {
            _ = fixture.Press(Key.PageDown, KeyModifiers.None);
            presses++;
        }

        var start = view.ScrollY - view.Layout.SlotOf(1).Y;
        _ = fixture.Press(Key.PageUp, KeyModifiers.None);
        var end = view.Layout.SlotOf(0).Bottom - view.Bounds.Height - view.ScrollY;

        await Assert.That(presses).IsEqualTo(1 + 1);
        await Assert.That(start).IsEqualTo(0);
        await Assert.That(end).IsEqualTo(0);
        await Assert.That(view.CurrentSheet).IsEqualTo(0);
    }

    /// <summary>Verifies that one notch of the wheel turns one sheet, and that a touchpad must scroll as far before it turns, however many parts it reports.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_TurnsOnceANotchHoweverItIsReported()
    {
        using var fixture = Paged(Fits);
        var view = fixture.View;

        _ = fixture.Wheel(-1, KeyModifiers.None);
        var notched = view.CurrentSheet;
        var early = -1;
        for (var part = 0; part < TouchParts; part++)
        {
            early = view.CurrentSheet;
            _ = fixture.Send(WindowEventKind.Scrolled, 0, -TouchPart, 0, KeyModifiers.None);
        }

        var touched = view.CurrentSheet;
        _ = fixture.Send(WindowEventKind.Scrolled, 0, -TouchPart, 0, KeyModifiers.None);
        _ = fixture.Send(WindowEventKind.Scrolled, 0, TouchPart, 0, KeyModifiers.None);

        using (Assert.Multiple())
        {
            await Assert.That(notched).IsEqualTo(1);
            await Assert.That(early).IsEqualTo(1);
            await Assert.That(touched).IsEqualTo(1 + 1);
            await Assert.That(view.CurrentSheet).IsEqualTo(touched);
            await Assert.That(view.Travel.Push).IsNegative();
        }
    }

    /// <summary>Verifies that a sheet code asks for, a point revealed and a zoom all keep the view on one sheet, and that a spread shows both its sheets.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Jumps_LandOnOneRow()
    {
        using var fixture = Paged(1);
        var view = fixture.View;
        view.CurrentSheet = 1 + 1;
        fixture.Paint();
        var jumped = view.ScrollY - view.Layout.SlotOf(1 + 1).Y;

        var tall = view.Layout.SizeOf(1).Height;
        ElementSheets.Reveal(fixture.Host, view, new(1, 1, tall - 1));
        var revealed = ElementSheets.SlotShown(view);
        ElementSheets.Reveal(fixture.Host, view, new(1, 1, 1));
        var revealedTop = ElementSheets.SlotShown(view);
        view.Zoom = Fits;
        fixture.Paint();
        var zoomed = ElementSheets.SlotShown(view);

        view.Arrangement = SheetArrangement.Spread;
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(jumped).IsEqualTo(0);
            await Assert.That(revealed).IsEqualTo(1);
            await Assert.That(revealedTop).IsEqualTo(1);
            await Assert.That(zoomed).IsEqualTo(1);
            await Assert.That(InView(fixture)).IsEqualTo(1 + 1);
        }
    }

    /// <summary>Verifies that a row or tiles shown one at a time are one sheet each, and that showing every row again keeps the sheet.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetArrangement.Row)]
    [Arguments(SheetArrangement.Wrapped)]
    public async Task Row_ShowsOneSheetEach(SheetArrangement arrangement)
    {
        using var fixture = Paged(Fits);
        var view = fixture.View;
        view.Arrangement = arrangement;
        fixture.Paint();
        _ = fixture.Press(Key.PageDown, KeyModifiers.None);
        var alone = InView(fixture);
        var sheet = view.CurrentSheet;

        view.IsPaged = false;
        fixture.Paint();

        await Assert.That(alone).IsEqualTo(1);
        await Assert.That(sheet).IsEqualTo(1);
        await Assert.That(view.CurrentSheet).IsEqualTo(1);
        await Assert.That(view.Layout.SlotAt(0)).IsEqualTo(-1);
    }

    /// <summary>Verifies that members take only what they can use, that setting the same value does nothing, and that only a layout of single rows has slots.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_KeepTheViewConsistent()
    {
        using var fixture = Paged(Fits);
        var view = fixture.View;
        view.IsPaged = true;
        var pending = view.PendingSheet;
        view.GridSpacing = double.NaN;
        var spacing = view.GridSpacing;
        view.GridSpacing = spacing - Fits;
        view.IsPaged = false;
        fixture.Paint();

        await Assert.That(pending).IsEqualTo(-1);
        await Assert.That(spacing).IsEqualTo(0);
        await Assert.That(view.GridSpacing).IsEqualTo(0);
        await Assert.That(() => view.Layout.SlotOf(0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies that a row read from right to left keeps the sheet shown as it turns round, and that a new source starts at its first sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightToLeft_KeepsTheSheetAndStartsAtTheFirst()
    {
        using var fixture = new SheetViewFixture(Sheets);
        using var next = new ScriptedSource(Sheets);
        var view = fixture.View;
        view.Arrangement = SheetArrangement.Row;
        view.CurrentSheet = 1;
        fixture.Paint();

        view.IsRightToLeft = true;
        fixture.Paint();
        var turned = view.CurrentSheet;
        view.IsRightToLeft = true;
        view.Source = next;
        fixture.Paint();

        await Assert.That(turned).IsEqualTo(1);
        await Assert.That(view.CurrentSheet).IsEqualTo(0);
    }

    /// <summary>Verifies that a drag past the edge of a sheet shown alone, whose end is nearest the sheet itself, stays on that sheet's units.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointNear_StaysOnTheSheetShown()
    {
        using var fixture = Paged(Fits);
        using var empty = new SheetViewFixture(0);
        empty.Paint();

        var below = ElementSheets.PointNear(fixture.View, 1, SheetViewFixture.Side - 1);
        var none = ElementSheets.PointNear(empty.View, 1, 1);

        await Assert.That(below.Sheet).IsEqualTo(0);
        await Assert.That(below.X).IsNegative();
        await Assert.That(below.Y).IsGreaterThan(fixture.Source.SizeOf(0).Height);
        await Assert.That(none.Sheet).IsEqualTo(-1);
    }

    /// <summary>Verifies that the view glides at the speed asked for, frame by frame, and that a long pause between frames is no jump.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollSpeed_GlidesAtThatSpeed()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var clock = Start(fixture, Speed);
        fixture.Paint();
        var atStart = fixture.View.ScrollY;
        clock.Advance(Frame);
        fixture.Paint();
        var oneFrame = fixture.View.ScrollY;
        fixture.Paint();
        var noTime = fixture.View.ScrollY;
        clock.Advance(TimeSpan.FromMinutes(1));
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(atStart).IsEqualTo(0);
            await Assert.That(Math.Abs(oneFrame - (Speed * Frame.TotalSeconds))).IsLessThan(Slack);
            await Assert.That(noTime).IsEqualTo(oneFrame);
            await Assert.That(fixture.View.ScrollY).IsLessThan(oneFrame + Speed);
            await Assert.That(fixture.Host.IsAnimating).IsTrue();
        }
    }

    /// <summary>Verifies that the view steps whole lines at the same speed while motion is reduced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollSpeed_StepsLinesWhileMotionIsReduced()
    {
        using var fixture = new SheetViewFixture(Sheets);
        fixture.Host.Look = fixture.Host.Look with { ReduceMotion = true };
        var clock = Start(fixture, Speed);
        var line = fixture.Host.Look.Metrics.RowHeight * (1 + 1);
        var places = new HashSet<double>();
        for (var frame = 0; frame < WholeNotch; frame++)
        {
            fixture.Paint();
            _ = places.Add(fixture.View.ScrollY);
            clock.Advance(Frame);
        }

        await Assert.That(places.Count).IsGreaterThan(1 + 1);
        await Assert.That(places).All(place => Math.Abs(place % line) < Slack);
    }

    /// <summary>Verifies that the view stops and signals at the end of the sheets, and that code stopping it signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollSpeed_StopsAtTheEnd()
    {
        using var fixture = new SheetViewFixture(1);
        var view = fixture.View;
        var speeds = new List<double>();
        using var watch = view.ScrollSpeedChanged.SubscribeSafe(speeds.Add);
        view.ScrollSpeed = Speed;
        view.ScrollSpeed = double.NaN;
        view.StopScrolling();
        var quiet = speeds.Count;
        var clock = Start(fixture, Speed * Speed);
        for (var frame = 0; frame < MostPresses; frame++)
        {
            fixture.Paint();
            clock.Advance(Frame);
        }

        fixture.Paint();

        await Assert.That(quiet).IsEqualTo(0);
        await Assert.That(speeds).IsEquivalentTo([0.0]);
        await Assert.That(view.ScrollSpeed).IsEqualTo(0);
        await Assert.That(view.ScrollY).IsEqualTo(view.Layout.ExtentHeight - view.Bounds.Height);
        await Assert.That(fixture.Host.IsAnimating).IsFalse();
    }

    /// <summary>Verifies that a sheet shown alone stays as long as a view's height takes to scroll before the next one shows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollSpeed_GivesASheetShownAloneItsTime()
    {
        using var fixture = Paged(Fits);
        var clock = Start(fixture, SheetViewFixture.Side);
        var frames = 0;
        while (fixture.View.CurrentSheet == 0 && frames < WholeNotch)
        {
            fixture.Paint();
            clock.Advance(Frame);
            frames++;
        }

        await Assert.That(frames * Frame.TotalSeconds).IsBetween(1, 1 + Slack);
    }

    /// <summary>Verifies that a drag that chooses, held below the view, scrolls it and keeps choosing up to the sheet it reaches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_HeldOutsideTheViewScrollsIt()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var clock = Start(fixture, 0);
        fixture.View.PointerMode = SheetPointerMode.Choose;
        var spans = new List<SheetSpan>();
        using var watch = fixture.View.SpanChosen.SubscribeSafe(spans.Add);
        const int Middle = SheetViewFixture.Side / 2;
        _ = fixture.Move(Middle, Middle);
        _ = fixture.Down(Middle, Middle);
        _ = fixture.Move(Middle, SheetViewFixture.Side + Middle);
        fixture.Paint();
        var first = spans[^1].End;
        clock.Advance(Frame);
        fixture.Paint();
        var last = spans[^1].End;
        var scrolled = fixture.View.ScrollY;
        _ = fixture.Up(Middle, SheetViewFixture.Side + Middle);
        clock.Advance(Frame);
        fixture.Paint();

        using (Assert.Multiple())
        {
            await Assert.That(scrolled).IsPositive();
            await Assert.That(last.Sheet > first.Sheet || last.Y > first.Y).IsTrue();
            await Assert.That(spans[^1].IsFinished).IsTrue();
            await Assert.That(fixture.View.ScrollY).IsEqualTo(scrolled);
            await Assert.That(fixture.Host.IsAnimating).IsFalse();
        }
    }

    /// <summary>Makes a focused view that shows one row at a time, and draws it.</summary>
    /// <param name="zoom">The zoom.</param>
    /// <returns>The fixture.</returns>
    private static SheetViewFixture Paged(double zoom)
    {
        var fixture = new SheetViewFixture(Sheets);
        fixture.View.IsPaged = true;
        fixture.View.Zoom = zoom;
        fixture.Host.Focus(fixture.View);
        fixture.Paint();
        return fixture;
    }

    /// <summary>Gives a fixture a clock the test moves, and its view a scroll speed.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="speed">The speed.</param>
    /// <returns>The clock.</returns>
    private static HandClock Start(SheetViewFixture fixture, double speed)
    {
        var clock = new HandClock();
        clock.Advance(Frame);
        fixture.Host.Time = clock;
        fixture.View.ScrollSpeed = speed;
        return clock;
    }

    /// <summary>Counts the sheets that show in a view.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <returns>The count.</returns>
    private static int InView(SheetViewFixture fixture)
    {
        var view = fixture.View;
        var count = 0;
        for (var sheet = 0; sheet < view.Layout.Count; sheet++)
        {
            count += ElementSheets.PlaceOf(view, sheet).Bounds.Intersects(view.Bounds) ? 1 : 0;
        }

        return count;
    }
}
