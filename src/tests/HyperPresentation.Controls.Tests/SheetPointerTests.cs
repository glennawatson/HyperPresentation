// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for the pointer on a sheet view: repeated clicks, held keys, hovering, its shape, and moving the sheets while the main button chooses.</summary>
public sealed class SheetPointerTests
{
    /// <summary>The sheets of the source.</summary>
    private const int Sheets = 4;

    /// <summary>The middle of the view.</summary>
    private const int Middle = SheetViewFixture.Side / 2;

    /// <summary>A drag, in pixels.</summary>
    private const int Dragged = 80;

    /// <summary>A place on the scroll bar down the view.</summary>
    private const int OnBar = SheetViewFixture.Side - 2;

    /// <summary>A time after which a press is no repeat.</summary>
    private static readonly TimeSpan Later = TimeSpan.FromSeconds(2);

    /// <summary>Verifies that presses in one place count up until one comes late or elsewhere, and that a drag starts the count again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clicks_CountRepeatsInOnePlace()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out var clock);
        var clicks = new List<int>();
        using var watch = fixture.View.SheetClicked.SubscribeSafe(point => clicks.Add(point.Repeats));

        Click(fixture, Middle);
        Click(fixture, Middle);
        Click(fixture, Middle);
        Click(fixture, Middle + Dragged);
        clock.Advance(Later);
        Click(fixture, Middle + Dragged);
        _ = fixture.Down(Middle, Middle);
        _ = fixture.Up(Middle, Middle + Dragged);
        Click(fixture, Middle);

        await Assert.That(clicks).IsEquivalentTo([0, 1, 1 + 1, 0, 0, 0]);
    }

    /// <summary>Verifies that a click and the start of a span carry the keys held when the button was pressed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Points_CarryTheKeysHeld()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        var clicked = default(SheetPoint);
        var span = default(SheetSpan);
        using var clicks = fixture.View.SheetClicked.SubscribeSafe(point => clicked = point);
        using var spans = fixture.View.SpanChosen.SubscribeSafe(chosen => span = chosen);

        _ = fixture.Send(WindowEventKind.PointerDown, Middle, Middle, (uint)PointerButtons.Left, KeyModifiers.Shift);
        _ = fixture.Up(Middle, Middle);
        _ = fixture.Send(WindowEventKind.PointerDown, Middle, Middle, (uint)PointerButtons.Left, KeyModifiers.Alt);
        _ = fixture.Move(Middle, Middle + Dragged);

        await Assert.That(clicked.Held).IsEqualTo(KeyModifiers.Shift);
        await Assert.That(span.Start.Held).IsEqualTo(KeyModifiers.Alt);
        await Assert.That(span.Start.Repeats).IsEqualTo(1);
    }

    /// <summary>Verifies that moving over the view signals the point, on a sheet or beside them, unless the overlay takes the move or the view is off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hovered_SignalsWhatIsUnderThePointer()
    {
        using var fixture = Painted(SheetPointerMode.Pan, out _);
        var sheets = new List<int>();
        using var watch = fixture.View.Hovered.SubscribeSafe(point => sheets.Add(point.Sheet));

        _ = fixture.Move(Middle, Middle);
        _ = fixture.Move(1, 1);
        fixture.View.IsEnabled = false;
        fixture.View.HoverOver(new(1, 0, 0));

        await Assert.That(sheets).IsEquivalentTo([0, -1]);
    }

    /// <summary>Verifies the pointer's shape: the app's over the sheets, the arrow over a scroll bar, and the move arrows while the sheets are or can be moved.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cursor_FollowsTheAppAndTheDrag()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        fixture.View.Cursor = PointerCursor.Text;
        fixture.Host.Focus(fixture.View);

        _ = fixture.Move(Middle, Middle);
        var over = Shape(fixture);
        _ = fixture.Press(Key.Space, KeyModifiers.None);
        var ready = Shape(fixture);
        _ = fixture.Down(Middle, Middle);
        var grabbed = Shape(fixture);
        _ = fixture.Up(Middle, Middle);
        _ = fixture.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.Space, KeyModifiers.None);
        _ = fixture.Move(OnBar, Middle);
        var bar = Shape(fixture);
        _ = fixture.Down(OnBar, Middle);
        var dragged = Shape(fixture);
        _ = fixture.Up(OnBar, Middle);
        fixture.View.Zoom = 1 + 1;
        fixture.Paint();
        _ = fixture.Down(Middle, OnBar);
        var across = Shape(fixture);
        _ = fixture.Up(Middle, OnBar);
        _ = fixture.Send(WindowEventKind.PointerDown, Middle, Middle, (uint)PointerButtons.Middle, KeyModifiers.None);
        var middle = Shape(fixture);

        using (Assert.Multiple())
        {
            await Assert.That(over).IsEqualTo(PointerCursor.Text);
            await Assert.That(ready).IsEqualTo(PointerCursor.Move);
            await Assert.That(grabbed).IsEqualTo(PointerCursor.Move);
            await Assert.That(bar).IsEqualTo(PointerCursor.Arrow);
            await Assert.That(dragged).IsEqualTo(PointerCursor.Arrow);
            await Assert.That(across).IsEqualTo(PointerCursor.Arrow);
            await Assert.That(middle).IsEqualTo(PointerCursor.Move);
        }
    }

    /// <summary>Verifies that the app's shape stays while a drag chooses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Cursor_StaysWhileChoosing()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        fixture.View.Cursor = PointerCursor.Cross;
        _ = fixture.Down(Middle, Middle);
        _ = fixture.Move(Middle, Middle + Dragged);

        await Assert.That(Shape(fixture)).IsEqualTo(PointerCursor.Cross);
    }

    /// <summary>Verifies that an overlay that only takes input draws nothing and needs no drawing of its own, and that a press it takes is not the view's.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Overlay_CanOnlyTakeInput()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        var overlay = new PressTaker();
        fixture.View.Overlay = overlay;
        fixture.Paint();
        _ = fixture.Down(Middle, Middle);

        await Assert.That(overlay.Sheet).IsEqualTo(0);
        await Assert.That(fixture.View.Dragging).IsEqualTo(SheetDrag.None);
    }

    /// <summary>Verifies that the middle button moves the sheets while the main one chooses, and that letting it go in place is no click.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MiddleButton_MovesTheSheets()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        var signals = 0;
        using var clicks = fixture.View.SheetClicked.SubscribeSafe(_ => signals++);
        using var spans = fixture.View.SpanChosen.SubscribeSafe(_ => signals++);

        _ = fixture.Send(WindowEventKind.PointerDown, Middle, Middle, (uint)PointerButtons.Middle, KeyModifiers.None);
        _ = fixture.Move(Middle, Middle - Dragged);
        _ = fixture.Send(WindowEventKind.PointerUp, Middle, Middle - Dragged, (uint)PointerButtons.Middle, KeyModifiers.None);
        var scrolled = fixture.View.ScrollY;
        _ = fixture.Send(WindowEventKind.PointerDown, Middle, Middle, (uint)PointerButtons.Middle, KeyModifiers.None);
        _ = fixture.Send(WindowEventKind.PointerUp, Middle, Middle, (uint)PointerButtons.Middle, KeyModifiers.None);

        await Assert.That(scrolled).IsEqualTo(Dragged);
        await Assert.That(signals).IsEqualTo(0);
    }

    /// <summary>Verifies that Space held makes a drag move the sheets and then scrolls nothing, and that Space alone scrolls once it is let go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_MovesOrScrolls()
    {
        using var fixture = Painted(SheetPointerMode.Choose, out _);
        var view = fixture.View;
        fixture.Host.Focus(view);

        _ = fixture.Press(Key.Space, KeyModifiers.None);
        _ = fixture.Down(Middle, Middle);
        _ = fixture.Move(Middle, Middle - Dragged);
        _ = fixture.Up(Middle, Middle - Dragged);
        _ = fixture.Press(Key.Space, KeyModifiers.None);
        _ = fixture.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.Space, KeyModifiers.None);
        var moved = view.ScrollY;
        _ = fixture.Press(Key.Space, KeyModifiers.None);
        var held = view.ScrollY;
        _ = fixture.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.Space, KeyModifiers.None);
        var scrolled = view.ScrollY;
        var again = fixture.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.Space, KeyModifiers.None);
        var other = fixture.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.A, KeyModifiers.None);

        using (Assert.Multiple())
        {
            await Assert.That(moved).IsEqualTo(Dragged);
            await Assert.That(held).IsEqualTo(moved);
            await Assert.That(scrolled).IsGreaterThan(held);
            await Assert.That(again).IsFalse();
            await Assert.That(other).IsFalse();
        }
    }

    /// <summary>Verifies that Space scrolls as soon as it is pressed while the main button moves the sheets, and with Control does nothing here.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Space_ScrollsAtOnceWhilePanning()
    {
        using var pan = Painted(SheetPointerMode.Pan, out _);
        pan.Host.Focus(pan.View);
        _ = pan.Press(Key.Space, KeyModifiers.None);
        using var choose = Painted(SheetPointerMode.Choose, out _);
        choose.Host.Focus(choose.View);
        _ = choose.Press(Key.Space, KeyModifiers.Control);

        await Assert.That(pan.View.ScrollY).IsPositive();
        await Assert.That(choose.View.IsSpaceHeld).IsFalse();
    }

    /// <summary>Makes a drawn view with a clock the test moves.</summary>
    /// <param name="mode">What the main button does.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The fixture.</returns>
    private static SheetViewFixture Painted(SheetPointerMode mode, out HandClock clock)
    {
        clock = new();
        clock.Advance(Later);
        var fixture = new SheetViewFixture(Sheets);
        fixture.Host.Time = clock;
        fixture.View.PointerMode = mode;
        fixture.Paint();
        return fixture;
    }

    /// <summary>Clicks on the middle line of the view.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <param name="y">How far down.</param>
    private static void Click(SheetViewFixture fixture, int y)
    {
        _ = fixture.Down(Middle, y);
        _ = fixture.Up(Middle, y);
    }

    /// <summary>Gets the pointer's shape now.</summary>
    /// <param name="fixture">The fixture.</param>
    /// <returns>The shape.</returns>
    private static PointerCursor Shape(SheetViewFixture fixture) => UiWindow.CursorFor(fixture.View, fixture.Host);

    /// <summary>An overlay that takes every event, remembers the sheet, and leaves drawing out.</summary>
    private sealed class PressTaker : ISheetOverlay
    {
        /// <summary>Gets the sheet of the last event.</summary>
        internal int Sheet { get; private set; } = -1;

        /// <inheritdoc/>
        public bool Handle(in WindowEvent windowEvent, in SheetPoint point)
        {
            Sheet = point.Sheet;
            return true;
        }
    }
}
