// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how sheet views lay out, scroll, zoom and take input: keys, the wheel, drags, scroll bars, fits and the overlay.</summary>
public sealed class ElementSheetsTests
{
    /// <summary>The sheets of most tests.</summary>
    private const int Sheets = 6;

    /// <summary>A zoom at which the sheets fit across the view.</summary>
    private const double FitsAcross = 0.5;

    /// <summary>A zoom far above the least, to scroll across.</summary>
    private const double Large = 2;

    /// <summary>The distance in pixels a test lets a scroll differ by.</summary>
    private const double Slack = 1;

    /// <summary>The times a key repeats in a test.</summary>
    private const int Repeats = 3;

    /// <summary>The key zoom step.</summary>
    private const double KeyStep = 1.25;

    /// <summary>The pixels past a thumb a press pages from.</summary>
    private const int BesideThumb = 6;

    /// <summary>The pixels a drag moves.</summary>
    private const int DragDistance = 40;

    /// <summary>The scroll a view is given before tests that scroll back.</summary>
    private const double Scrolled = 300;

    /// <summary>The distance past the end of the sheets.</summary>
    private const double Far = 100_000;

    /// <summary>Half, to find the middle of a box.</summary>
    private const double Half = 0.5;

    /// <summary>A quarter, to find a point above the middle of a box.</summary>
    private const double Quarter = 0.25;

    /// <summary>The left of a test area, in sheet units.</summary>
    private const double AreaLeft = 40;

    /// <summary>The top of a test area, in sheet units.</summary>
    private const double AreaTop = 60;

    /// <summary>The side of a test area, in sheet units.</summary>
    private const double AreaSide = 100;

    /// <summary>A tolerance for zooms that should be equal.</summary>
    private const double Tight = 0.01;

    /// <summary>The rows an arrow key scrolls.</summary>
    private const int RowsPerArrow = 2;

    /// <summary>A point across a sheet beyond the view's right edge, in the sheet's units.</summary>
    private const double WideX = 700;

    /// <summary>Device pixels per point at a zoom of one.</summary>
    private const double PixelsPerPoint = 96.0 / 72.0;

    /// <summary>Part way through an easing zoom, in milliseconds.</summary>
    private const int MidEaseMilliseconds = 80;

    /// <summary>Verifies that the arrow, page, Space, Home and End keys scroll down the sheets, and Shift with Space scrolls back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_ScrollDownTheSheets()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var look = fixture.Host.Look;
        var line = look.Metrics.RowHeight * RowsPerArrow;
        var page = Math.Max(line, view.Bounds.Height - look.Metrics.RowHeight);
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.Down, KeyModifiers.None);
        var afterDown = view.ScrollY;
        _ = fixture.Press(Key.Up, KeyModifiers.None);
        var afterUp = view.ScrollY;
        _ = fixture.Press(Key.PageDown, KeyModifiers.None);
        var afterPageDown = view.ScrollY;
        _ = fixture.Press(Key.PageUp, KeyModifiers.None);
        _ = fixture.Press(Key.Space, KeyModifiers.None);
        var afterSpace = view.ScrollY;
        _ = fixture.Press(Key.Space, KeyModifiers.Shift);
        var afterShiftSpace = view.ScrollY;
        _ = fixture.Press(Key.End, KeyModifiers.None);
        var atEnd = view.ScrollY;
        _ = fixture.Press(Key.Home, KeyModifiers.None);

        await Assert.That(afterDown).IsEqualTo(line).Within(Slack);
        await Assert.That(afterUp).IsEqualTo(0).Within(Slack);
        await Assert.That(afterPageDown).IsEqualTo(page).Within(Slack);
        await Assert.That(afterSpace).IsEqualTo(page).Within(Slack);
        await Assert.That(afterShiftSpace).IsEqualTo(0).Within(Slack);
        await Assert.That(atEnd).IsEqualTo(view.Layout.ExtentHeight - view.Bounds.Height).Within(Slack);
        await Assert.That(view.ScrollY).IsEqualTo(0).Within(Slack);
    }

    /// <summary>Verifies that keys that cannot scroll further, or that the view does not use, are not taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_AtTheEdgesOrUnknown_AreNotUsed()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        fixture.Host.Focus(view);

        var up = fixture.Press(Key.Up, KeyModifiers.None);
        var other = fixture.Press(Key.Escape, KeyModifiers.None);

        await Assert.That(up).IsFalse();
        await Assert.That(other).IsFalse();
        await Assert.That(view.ScrollY).IsEqualTo(0);
    }

    /// <summary>Verifies that Left and Right scroll across when the sheets are wider than the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeftAndRight_ScrollAcrossWhenTheSheetsAreWide()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.Right, KeyModifiers.None);
        var right = view.ScrollX;
        _ = fixture.Press(Key.Left, KeyModifiers.None);

        await Assert.That(view.Layout.ExtentWidth).IsGreaterThan(view.Bounds.Width);
        await Assert.That(right).IsGreaterThan(0);
        await Assert.That(view.ScrollX).IsEqualTo(0).Within(Slack);
    }

    /// <summary>Verifies that Left and Right move a whole sheet when the sheets fit across, and stop at the first and last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeftAndRight_MoveBetweenSheetsWhenTheyFit()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var reached = new List<int>();
        using var watch = view.CurrentSheetChanged.SubscribeSafe(reached.Add);
        view.Zoom = FitsAcross;
        fixture.Paint();
        fixture.Host.Focus(view);

        var stuckAtFirst = fixture.Press(Key.Left, KeyModifiers.None);
        var moved = fixture.Press(Key.Right, KeyModifiers.None);
        fixture.Paint();
        var second = view.CurrentSheet;
        var back = fixture.Press(Key.Left, KeyModifiers.None);
        view.CurrentSheet = Sheets - 1;
        fixture.Paint();
        var stuckAtLast = fixture.Press(Key.Right, KeyModifiers.None);

        await Assert.That(stuckAtFirst).IsFalse();
        await Assert.That(moved).IsTrue();
        await Assert.That(second).IsEqualTo(1);
        await Assert.That(back).IsTrue();
        await Assert.That(reached[0]).IsEqualTo(1);
        await Assert.That(stuckAtLast).IsFalse();
    }

    /// <summary>Verifies that Control with Plus, Minus and 0 zoom, signalling each, and other keys with Control are not taken.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlKeys_Zoom()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var zooms = new List<double>();
        using var watch = view.ZoomChanged.SubscribeSafe(zooms.Add);
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.Plus, KeyModifiers.Control);
        var larger = view.Zoom;
        _ = fixture.Press(Key.Minus, KeyModifiers.Control);
        _ = fixture.Press(Key.Minus, KeyModifiers.Control);
        var smaller = view.Zoom;
        _ = fixture.Press(Key.Digit0, KeyModifiers.Control);
        var other = fixture.Press(Key.Escape, KeyModifiers.Control);

        await Assert.That(larger).IsEqualTo(KeyStep).Within(Tight);
        await Assert.That(smaller).IsLessThan(1);
        await Assert.That(view.Zoom).IsEqualTo(1);
        await Assert.That(zooms.Count).IsEqualTo(Repeats + 1);
        await Assert.That(other).IsFalse();
    }

    /// <summary>Verifies that the wheel scrolls down, Shift scrolls across, and a sideways wheel scrolls across too.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_ScrollsDownAcrossAndSideways()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;

        var down = fixture.Wheel(-1, KeyModifiers.None);
        var afterDown = view.ScrollY;
        var across = fixture.Wheel(-1, KeyModifiers.Shift);
        var afterAcross = view.ScrollX;
        _ = fixture.Move(SheetViewFixture.Side >> 1, SheetViewFixture.Side >> 1);
        var sideways = fixture.Send(WindowEventKind.Scrolled, -WindowEvent.ScrollNotch, 0, 0, KeyModifiers.None);

        await Assert.That(down).IsTrue();
        await Assert.That(afterDown).IsGreaterThan(0);
        await Assert.That(across).IsTrue();
        await Assert.That(afterAcross).IsGreaterThan(0);
        await Assert.That(sideways).IsTrue();
        await Assert.That(view.ScrollX).IsGreaterThan(afterAcross);
    }

    /// <summary>Verifies that sheets set in one row that fit down the view scroll across by the plain wheel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wheel_OverARowThatFitsDown_ScrollsAcross()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.Arrangement = SheetArrangement.Row;
        view.Fit = SheetFit.Page;
        fixture.Paint();

        var used = fixture.Wheel(-1, KeyModifiers.None);

        await Assert.That(used).IsTrue();
        await Assert.That(view.ScrollY).IsEqualTo(0);
        await Assert.That(view.ScrollX).IsGreaterThan(0);
    }

    /// <summary>Verifies a row that runs from right to left opens at its first sheet, at the right, and a change of direction keeps the sheet shown.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RightToLeftRow_OpensAtItsFirstSheet()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.Arrangement = SheetArrangement.Row;
        fixture.Paint();

        view.IsRightToLeft = true;
        fixture.Paint();
        var first = view.Layout.BoundsOf(0);

        await Assert.That(view.CurrentSheet).IsEqualTo(0);
        await Assert.That(first.X - view.ScrollX).IsLessThan(view.Bounds.Width);
        await Assert.That(first.Right - view.ScrollX).IsGreaterThan(0);
        await Assert.That(view.ScrollX).IsGreaterThan(0);
    }

    /// <summary>Verifies that Control with the wheel starts an easing zoom, and another notch while it runs builds on its target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlWheel_EasesAndExtendsTheTarget()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;

        _ = fixture.Wheel(1, KeyModifiers.Control);
        var first = view.Ease.To;
        _ = fixture.Wheel(1, KeyModifiers.Control);

        await Assert.That(view.Ease.IsRunning).IsTrue();
        await Assert.That(view.Ease.To).IsGreaterThan(first);
        await Assert.That(view.Fit).IsEqualTo(SheetFit.None);
    }

    /// <summary>Verifies that a key zoom stops an easing zoom first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyZoom_StopsAnEase()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        _ = fixture.Wheel(1, KeyModifiers.Control);
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.Plus, KeyModifiers.Control);

        await Assert.That(view.Ease.IsRunning).IsFalse();
    }

    /// <summary>Verifies that a drag on the sheets scrolls them and ends on release.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_OnTheSheetsScrollsThem()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.ScrollY = Scrolled;
        var bounds = view.Bounds;
        var startX = (int)(bounds.X + (bounds.Width * Half));
        var startY = (int)(bounds.Y + (bounds.Height * Half));

        var pressed = fixture.Down(startX, startY);
        var dragging = view.Dragging;
        var moved = fixture.Move(startX, startY + DragDistance);
        var released = fixture.Up(startX, startY + DragDistance);

        await Assert.That(pressed).IsTrue();
        await Assert.That(dragging).IsEqualTo(SheetDrag.Sheets);
        await Assert.That(moved).IsTrue();
        await Assert.That(view.ScrollY).IsEqualTo(Scrolled - DragDistance).Within(Slack);
        await Assert.That(released).IsTrue();
        await Assert.That(view.Dragging).IsEqualTo(SheetDrag.None);
        await Assert.That(fixture.Host.Pressed).IsNull();
        await Assert.That(fixture.Host.Focused).IsSameReferenceAs(view);
    }

    /// <summary>Verifies that a drag of the down scroll bar's thumb scrolls, and a press beside the thumb pages towards it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DownBar_DragsAndPages()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var bar = ElementSheets.BarDown(fixture.Host.Look, view);
        var thumb = Thumb(fixture, bar, down: true);
        var centre = (int)(thumb.Y + (thumb.Height * Half));
        var barX = (int)(bar.X + (bar.Width * Half));

        _ = fixture.Down(barX, centre);
        var dragging = view.Dragging;
        _ = fixture.Move(barX, centre + DragDistance);
        var dragged = view.ScrollY;
        _ = fixture.Up(barX, centre + DragDistance);
        view.ScrollY = Scrolled;
        thumb = Thumb(fixture, bar, down: true);
        _ = fixture.Down(barX, (int)thumb.Bottom + BesideThumb);
        var pagedDown = view.ScrollY;
        _ = fixture.Up(barX, (int)thumb.Bottom + BesideThumb);
        thumb = Thumb(fixture, bar, down: true);
        _ = fixture.Down(barX, (int)thumb.Y - BesideThumb);
        var pagedUp = view.ScrollY;
        _ = fixture.Up(barX, (int)thumb.Y - BesideThumb);

        await Assert.That(bar.Width).IsGreaterThan(0);
        await Assert.That(dragging).IsEqualTo(SheetDrag.Down);
        await Assert.That(dragged).IsGreaterThan(0);
        await Assert.That(pagedDown).IsGreaterThan(Scrolled);
        await Assert.That(pagedUp).IsLessThan(pagedDown);
    }

    /// <summary>Verifies that a drag of the across scroll bar's thumb scrolls, and a press beside the thumb pages towards it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AcrossBar_DragsAndPages()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var bar = ElementSheets.BarAcross(fixture.Host.Look, view);
        var thumb = Thumb(fixture, bar, down: false);
        var centre = (int)(thumb.X + (thumb.Width * Half));
        var barY = (int)(bar.Y + (bar.Height * Half));

        _ = fixture.Down(centre, barY);
        var dragging = view.Dragging;
        _ = fixture.Move(centre + DragDistance, barY);
        var dragged = view.ScrollX;
        _ = fixture.Up(centre + DragDistance, barY);
        thumb = Thumb(fixture, bar, down: false);
        _ = fixture.Down((int)thumb.Right + BesideThumb, barY);
        var pagedAcross = view.ScrollX;
        _ = fixture.Up((int)thumb.Right + BesideThumb, barY);
        thumb = Thumb(fixture, bar, down: false);
        _ = fixture.Down((int)thumb.X - BesideThumb, barY);
        var pagedBack = view.ScrollX;
        _ = fixture.Up((int)thumb.X - BesideThumb, barY);

        await Assert.That(bar.Width).IsGreaterThan(0);
        await Assert.That(dragging).IsEqualTo(SheetDrag.Across);
        await Assert.That(dragged).IsGreaterThan(0);
        await Assert.That(pagedAcross).IsGreaterThanOrEqualTo(dragged);
        await Assert.That(pagedBack).IsLessThan(pagedAcross);
    }

    /// <summary>Verifies that scroll bars are empty when the sheets fit the view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bars_AreEmptyWhenTheSheetsFit()
    {
        using var fixture = new SheetViewFixture(1);
        var view = fixture.View;
        view.Zoom = SheetView.MinZoom;
        fixture.Paint();

        await Assert.That(ElementSheets.BarDown(fixture.Host.Look, view).Width).IsEqualTo(0);
        await Assert.That(ElementSheets.BarAcross(fixture.Host.Look, view).Width).IsEqualTo(0);
    }

    /// <summary>Verifies that when only one bar is needed it runs the full length, and with both the bars leave the corner free.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Bars_LeaveTheCornerFreeWhenBothShow()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var look = fixture.Host.Look;
        var both = ElementSheets.BarDown(look, view);
        view.Zoom = FitsAcross;
        fixture.Paint();
        var only = ElementSheets.BarDown(look, view);

        await Assert.That(both.Height).IsLessThan(view.Bounds.Height);
        await Assert.That(only.Height).IsEqualTo(view.Bounds.Height);
        await Assert.That(ElementSheets.BarAcross(look, view).Width).IsEqualTo(0);
    }

    /// <summary>Verifies that a press the overlay takes starts no drag, and moves and releases outside a drag reach the overlay.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overlay_TakesPressesMovesAndReleasesOutsideADrag()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var overlay = new RecordingOverlay { Handles = true };
        view.Overlay = overlay;
        var bounds = view.Bounds;
        var x = (int)(bounds.X + (bounds.Width * Half));
        var y = (int)(bounds.Y + (bounds.Height * Half));

        var pressed = fixture.Down(x, y);
        var dragging = view.Dragging;
        _ = fixture.Send(WindowEventKind.PointerMoved, x, y, 0, KeyModifiers.None);
        var released = fixture.Up(x, y);

        await Assert.That(pressed).IsTrue();
        await Assert.That(dragging).IsEqualTo(SheetDrag.None);
        await Assert.That(released).IsTrue();
        await Assert.That(overlay.Kinds).IsEquivalentTo([WindowEventKind.PointerDown, WindowEventKind.PointerMoved, WindowEventKind.PointerUp], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(overlay.Points[0].IsOnSheet).IsTrue();
    }

    /// <summary>Verifies that a press and release in one place signals the point clicked, and a drag, a disabled view or a point on no sheet signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_SignalsThePointOnlyWithoutADrag()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var clicks = new List<SheetPoint>();
        using var watch = view.SheetClicked.SubscribeSafe(clicks.Add);
        var bounds = view.Bounds;
        var x = (int)(bounds.X + (bounds.Width * Half));
        var y = (int)(bounds.Y + (bounds.Height * Half));
        var expected = ElementSheets.PointAt(view, x, y);

        _ = fixture.Down(x, y);
        _ = fixture.Up(x, y);
        _ = fixture.Down(x, y);
        _ = fixture.Send(WindowEventKind.PointerMoved, x, y + (int)(bounds.Height * Half), 0, KeyModifiers.None);
        _ = fixture.Up(x, y + (int)(bounds.Height * Half));
        view.Clicked(new(-1, 0, 0));
        view.IsEnabled = false;
        view.Clicked(expected);

        await Assert.That(expected.IsOnSheet).IsTrue();
        await Assert.That(clicks).IsEquivalentTo([expected], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>
    /// Verifies that while choosing, a drag signals its span as it moves and finished when let go without scrolling, and a press and
    /// release in one place is a click with no span.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsTheSpanInsteadOfScrolling()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.PointerMode = SheetPointerMode.Choose;
        var spans = new List<SheetSpan>();
        var clicks = new List<SheetPoint>();
        using var spanWatch = view.SpanChosen.SubscribeSafe(spans.Add);
        using var clickWatch = view.SheetClicked.SubscribeSafe(clicks.Add);
        var bounds = view.Bounds;
        var x = (int)(bounds.X + (bounds.Width * Half));
        var top = (int)(bounds.Y + (bounds.Height * Quarter));
        var bottom = (int)(bounds.Y + (bounds.Height * Half));
        var start = ElementSheets.PointAt(view, x, top);
        var end = ElementSheets.PointAt(view, x, bottom);

        _ = fixture.Down(x, top);
        _ = fixture.Send(WindowEventKind.PointerMoved, x, bottom, 0, KeyModifiers.None);
        _ = fixture.Up(x, bottom);
        _ = fixture.Down(x, top);
        _ = fixture.Up(x, top);

        await Assert.That(view.ScrollY).IsEqualTo(0);
        await Assert.That(spans).IsEquivalentTo([new SheetSpan(start, end, false), new SheetSpan(start, end, true)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(clicks).IsEquivalentTo([start]);
    }

    /// <summary>
    /// Verifies that a shown area zooms the view, as the user's zoom, until the area fills it with its middle in the view's middle,
    /// and an area with no room changes nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShownArea_FillsTheView()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var zooms = new List<double>();
        using var watch = view.ZoomChanged.SubscribeSafe(zooms.Add);
        var area = new SheetArea(1, AreaLeft, AreaTop, AreaSide, AreaSide);

        view.ShownArea = area with { Width = 0 };
        fixture.Paint();
        var unchanged = view.Zoom;
        view.ShownArea = area;
        fixture.Paint();
        var bounds = view.Bounds;
        var middle = ElementSheets.PointAt(view, bounds.X + (bounds.Width * Half), bounds.Y + (bounds.Height * Half));

        await Assert.That(unchanged).IsEqualTo(1);
        await Assert.That(zooms.Count).IsEqualTo(1);
        await Assert.That(view.Zoom).IsGreaterThan(1);
        await Assert.That(view.Fit).IsEqualTo(SheetFit.None);
        await Assert.That(middle.Sheet).IsEqualTo(1);
        await Assert.That(middle.X).IsEqualTo(AreaLeft + (AreaSide * Half)).Within(1);
        await Assert.That(middle.Y).IsEqualTo(AreaTop + (AreaSide * Half)).Within(1);
    }

    /// <summary>Verifies an area between two points covers them whichever way round, and points on different sheets give an unusable area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Area_BetweenTwoPoints()
    {
        const int Sheet = 2;
        var area = SheetArea.Between(new(Sheet, AreaSide, AreaSide), new(Sheet, AreaLeft, AreaTop));
        var split = SheetArea.Between(new(1, 0, 0), new(Sheet, AreaSide, AreaSide));
        SheetArea expected = new(Sheet, AreaLeft, AreaTop, AreaSide - AreaLeft, AreaSide - AreaTop);

        await Assert.That(area).IsEqualTo(expected);
        await Assert.That(area.IsUsable).IsTrue();
        await Assert.That(split.IsUsable).IsFalse();
        await Assert.That((area with { X = double.NaN }).IsUsable).IsFalse();
    }

    /// <summary>Verifies that the overlay sees keys first and a key it takes scrolls nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overlay_SeesKeysFirst()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var overlay = new RecordingOverlay { Handles = true };
        view.Overlay = overlay;
        fixture.Host.Focus(view);

        var taken = fixture.Press(Key.Down, KeyModifiers.None);
        overlay.Handles = false;
        var scrolled = fixture.Press(Key.Down, KeyModifiers.None);

        await Assert.That(taken).IsTrue();
        await Assert.That(scrolled).IsTrue();
        await Assert.That(overlay.Kinds.Count).IsEqualTo(1 + 1);
        await Assert.That(overlay.Points[0].IsOnSheet).IsFalse();
        await Assert.That(view.ScrollY).IsGreaterThan(0);
    }

    /// <summary>Verifies that a view that is disabled, or while a list is open, takes no input.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Input_IsIgnoredWhileDisabledOrAListIsOpen()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        fixture.Host.Focus(view);
        using var combo = new ComboBox();
        fixture.Host.OpenList = combo;
        var withList = ElementSheets.Offer(fixture.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
        fixture.Host.OpenList = null;
        view.IsEnabled = false;
        var disabled = ElementSheets.Offer(fixture.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
        view.IsEnabled = true;
        var unrelated = ElementSheets.Offer(fixture.Host, new(WindowEventKind.Exposed, 0, 0, 0, 0));

        await Assert.That(withList).IsFalse();
        await Assert.That(disabled).IsFalse();
        await Assert.That(unrelated).IsFalse();
        await Assert.That(view.ScrollY).IsEqualTo(0);
    }

    /// <summary>Verifies that finding the point under a window point maps it to the sheet's units, and a point beside the sheets is on none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointAt_MapsToTheSheetsUnits()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var place = ElementSheets.PlaceOf(view, 0);
        var inside = ElementSheets.PointAt(view, place.Bounds.X + (place.Scale * Large), place.Bounds.Y + (place.Scale * Large));
        var outside = ElementSheets.PointAt(view, view.Bounds.X, view.Bounds.Y);
        var missing = ElementSheets.PlaceOf(view, Sheets + Sheets);

        await Assert.That(inside.Sheet).IsEqualTo(0);
        await Assert.That(inside.X).IsEqualTo(Large).Within(Slack);
        await Assert.That(inside.Y).IsEqualTo(Large).Within(Slack);
        await Assert.That(outside.IsOnSheet).IsFalse();
        await Assert.That(missing.Bounds.Width).IsEqualTo(0);
        await Assert.That(missing.Sheet).IsEqualTo(Sheets + Sheets);
    }

    /// <summary>Verifies that revealing a point scrolls it a third of the way down the view, across too when it is out of view, and ignores a sheet that is not there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reveal_ScrollsAPointIntoView()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var host = fixture.Host;
        var reached = new List<int>();
        using var watch = view.CurrentSheetChanged.SubscribeSafe(reached.Add);

        ElementSheets.Reveal(host, view, new(Sheets - 1, 1, 1));
        var downTo = view.ScrollY;
        ElementSheets.Reveal(host, view, new(Sheets - 1, WideX, 1));
        var acrossTo = view.ScrollX;
        ElementSheets.Reveal(host, view, new(Sheets - 1, 1, 1));
        var backTo = view.ScrollX;
        var before = view.ScrollY;
        ElementSheets.Reveal(host, view, new(-1, 0, 0));
        ElementSheets.Reveal(host, view, new(Sheets + Sheets, 0, 0));

        await Assert.That(downTo).IsGreaterThan(0);
        await Assert.That(acrossTo).IsGreaterThan(0);
        await Assert.That(backTo).IsLessThan(acrossTo);
        await Assert.That(view.ScrollY).IsEqualTo(before);
        await Assert.That(reached).IsNotEmpty();
    }

    /// <summary>Verifies that the public entry points refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EntryPoints_RefuseMissingArguments()
    {
        using var fixture = new SheetViewFixture(Sheets);

        await Assert.That(static () => ElementSheets.ScaleOf(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementSheets.Settle(null!, fixture.View)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementSheets.Settle(fixture.Host, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementSheets.PointAt(null!, 0, 0)).Throws<ArgumentNullException>();
        await Assert.That(static () => ElementSheets.PlaceOf(null!, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementSheets.Reveal(null!, fixture.View, default)).Throws<ArgumentNullException>();
        await Assert.That(() => ElementSheets.Reveal(fixture.Host, null!, default)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the scale follows the zoom and the display scale, and never passes the most the tile grid draws.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScaleOf_FollowsTheZoomAndIsCapped()
    {
        using var fixture = new SheetViewFixture(1);
        var look = fixture.Host.Look;

        await Assert.That(ElementSheets.ScaleOf(look, 1)).IsEqualTo((float)(PixelsPerPoint * look.Metrics.DisplayScale));
        await Assert.That(ElementSheets.ScaleOf(look, Far)).IsEqualTo(TileGrid.MaxScale);
    }

    /// <summary>Verifies that fitting to the width zooms so the sheets fill the view across, a page fit zooms smaller, a spread fits two sheets across, and a row fits the widest sheet.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_ZoomsToTheView()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;

        view.Fit = SheetFit.Width;
        fixture.Paint();
        var width = view.Zoom;
        view.Fit = SheetFit.Page;
        fixture.Paint();
        var page = view.Zoom;
        view.Arrangement = SheetArrangement.Spread;
        view.Fit = SheetFit.Width;
        fixture.Paint();
        var spread = view.Zoom;
        view.Arrangement = SheetArrangement.Row;
        view.Fit = SheetFit.Width;
        fixture.Paint();
        var row = view.Zoom;

        await Assert.That(width).IsLessThan(1);
        await Assert.That(page).IsLessThan(width);
        await Assert.That(spread).IsLessThan(width);
        await Assert.That(row).IsEqualTo(width).Within(Tight);
        await Assert.That(view.Layout.Options.Arrangement).IsEqualTo(SheetArrangement.Row);
    }

    /// <summary>Verifies that a fit with no sheets leaves the zoom alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_WithNoSheets_LeavesTheZoom()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.Zoom = Large;

        view.Source = null;
        view.Fit = SheetFit.Width;
        fixture.Paint();

        await Assert.That(view.Zoom).IsEqualTo(Large);
        await Assert.That(view.Layout.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that changing the zoom holds the point under the view's middle, and a sheet code asked for is scrolled to once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settle_HoldsTheMiddleAndScrollsToAskedSheets()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.CurrentSheet = Sheets - 1;
        fixture.Paint();
        var arrived = view.ScrollY;
        var pendingAfter = view.PendingSheet;
        view.Zoom = Large;
        fixture.Paint();

        await Assert.That(arrived).IsGreaterThan(0);
        await Assert.That(pendingAfter).IsEqualTo(-1);
        await Assert.That(view.ScrollY).IsGreaterThan(arrived);
    }

    /// <summary>Verifies that Settle steps an easing zoom to its target when its time is up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settle_FinishesAnEaseOncePastItsTime()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        var time = new SteppedClock();
        fixture.Host.Time = time;
        _ = fixture.Wheel(1, KeyModifiers.Control);
        time.Advance(TimeSpan.FromMilliseconds(MidEaseMilliseconds));
        fixture.Paint();
        var midway = view.Zoom;
        time.Advance(TimeSpan.FromSeconds(1));
        fixture.Paint();

        await Assert.That(midway).IsGreaterThanOrEqualTo(1);
        await Assert.That(view.Ease.IsRunning).IsFalse();
        await Assert.That(view.Zoom).IsEqualTo(view.Ease.To);
    }

    /// <summary>Verifies that a scroll that is not a number is repaired to the start when the view settles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Settle_RepairsAScrollThatIsNotANumber()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        view.ScrollX = double.NaN;
        view.ScrollY = double.NaN;

        fixture.Paint();

        await Assert.That(view.ScrollX).IsEqualTo(0);
        await Assert.That(view.ScrollY).IsEqualTo(0);
    }

    /// <summary>Verifies that keys the view does not use are not taken, whatever they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_TheViewDoesNotUse_AreNotTaken()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var taken = new List<Key>();
        foreach (var key in new[] { Key.Other, Key.Enter, Key.Escape, Key.Delete, Key.Back, Key.Tab, Key.F2, Key.A })
        {
            if (ElementSheets.Key(fixture.Host, fixture.View, key, KeyModifiers.None))
            {
                taken.Add(key);
            }
        }

        await Assert.That(taken).IsEmpty();
    }

    /// <summary>Verifies that pressing a view with no scroll bars starts a drag of the sheets, and a release with no press ends cleanly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Press_WithNoScrollBars_DragsTheSheets()
    {
        using var fixture = new SheetViewFixture(1);
        var view = fixture.View;
        view.Zoom = SheetView.MinZoom;
        fixture.Paint();
        const int x = SheetViewFixture.Side >> 1;
        const int y = SheetViewFixture.Side >> 1;

        var released = fixture.Up(x, y);
        _ = fixture.Down(x, y);
        var dragging = view.Dragging;
        _ = fixture.Up(x, y);

        await Assert.That(released).IsTrue();
        await Assert.That(dragging).IsEqualTo(SheetDrag.Sheets);
        await Assert.That(view.Dragging).IsEqualTo(SheetDrag.None);
    }

    /// <summary>Verifies that input is left to the tree while a menu is open or when the view is not what the event is aimed at.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Input_IsLeftToTheTreeWhileAMenuIsOpenOrAnotherElementHasFocus()
    {
        using var fixture = new SheetViewFixture(Sheets);
        fixture.Host.Focus(fixture.View);
        using var panel = new Column();
        fixture.Host.Menus.Add(new(panel, default, null));
        var withMenu = ElementSheets.Offer(fixture.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));
        fixture.Host.Menus.Clear();
        fixture.Host.Focus(null);
        var unfocused = ElementSheets.Offer(fixture.Host, new(WindowEventKind.KeyDown, 0, 0, (uint)Key.Down, 0));

        await Assert.That(withMenu).IsFalse();
        await Assert.That(unfocused).IsFalse();
    }

    /// <summary>Verifies that sheets with no size are laid out and fitted without dividing by nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Fit_WithSheetsOfNoSize_LeavesTheZoom()
    {
        using var fixture = new SheetViewFixture(Sheets);
        var view = fixture.View;
        fixture.Source.Size = new(0, 0);
        view.Refresh();

        view.Fit = SheetFit.Page;
        fixture.Paint();

        await Assert.That(view.Zoom).IsEqualTo(1);
        await Assert.That(view.Layout.TallestSheet).IsEqualTo(0);
    }

    /// <summary>Finds a scroll bar's thumb as the view draws it.</summary>
    /// <param name="fixture">The fixture holding the view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="down">Whether the bar runs down the view rather than across.</param>
    /// <returns>The thumb.</returns>
    private static LayoutRect Thumb(SheetViewFixture fixture, in LayoutRect bar, bool down)
    {
        var view = fixture.View;
        var layout = view.Layout;
        var look = fixture.Host.Look;
        return down
            ? ScrollPainter.ThumbBounds(look, bar, view.ScrollY / layout.ExtentHeight, view.Bounds.Height / layout.ExtentHeight)
            : ScrollPainter.ThumbBounds(look, bar, view.ScrollX / layout.ExtentWidth, view.Bounds.Width / layout.ExtentWidth);
    }

    /// <summary>A clock the test moves by hand.</summary>
    private sealed class SteppedClock : TimeProvider
    {
        /// <summary>The ticks passed.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Moves the clock on.</summary>
        /// <param name="by">How far.</param>
        public void Advance(TimeSpan by) => _ticks += by.Ticks;
    }
}
