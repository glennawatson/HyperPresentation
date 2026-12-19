// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Takes the pointer on a <see cref="SheetView"/>: the main button drags a scroll bar, moves the sheets or chooses a span over them,
/// the middle button and Space held always move the sheets, and a press let go in place is a click that knows how often it repeats.
/// </summary>
internal static class SheetPointer
{
    /// <summary>How far, in device pixels, the pointer may move between press and release for a click.</summary>
    private const double ClickSlop = 4;

    /// <summary>The longest time between the presses of a double click.</summary>
    private static readonly TimeSpan RepeatTime = TimeSpan.FromMilliseconds(500);

    /// <summary>Gets the pointer's shape over a view: the move arrows while its sheets are held, the arrow over its scroll bars, else the one the app set.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <returns>The shape.</returns>
    internal static PointerCursor CursorOf(ElementHost host, SheetView view)
    {
        var dragging = view.Dragging;
        var isFree = dragging == SheetDrag.None;
        if (isFree ? IsOnBar(host.Look, view, host.PointerAt.X, host.PointerAt.Y) : dragging is SheetDrag.Down or SheetDrag.Across)
        {
            return PointerCursor.Arrow;
        }

        return dragging is SheetDrag.Sheets or SheetDrag.Grab || (isFree && view.IsSpaceHeld) ? PointerCursor.Move : view.Cursor;
    }

    /// <summary>Starts a drag of a scroll bar or of the sheets, or gives the press to the overlay.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The press.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    internal static bool Press(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        var x = windowEvent.X;
        var y = windowEvent.Y;
        var look = host.Look;
        var down = ElementSheets.BarDown(look, view);
        var across = ElementSheets.BarAcross(look, view);
        host.PointerAt = new(x, y, 0, 0);
        if (host.Focused != view)
        {
            // Space let go in another control is not heard here, so a view taking the focus starts without it.
            view.IsSpaceHeld = false;
            host.Focus(view);
            host.FocusVisible = false;
        }

        if (down.Width > 0 && down.Contains(x, y))
        {
            StartBarDrag(look, view, down, y, SheetDrag.Down);
        }
        else if (across.Width > 0 && across.Contains(x, y))
        {
            StartBarDrag(look, view, across, x, SheetDrag.Across);
        }
        else
        {
            StartOnSheets(host, view, windowEvent);
        }

        view.DragX = x;
        view.DragY = y;
        view.DragScrollX = view.ScrollX;
        view.DragScrollY = view.ScrollY;
        host.Pressed = view;
        view.Invalidate(false);
        return true;
    }

    /// <summary>Follows a drag of a scroll bar or the sheets, or offers the move to the overlay and signals the point under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The move.</param>
    /// <returns><see langword="true"/> while the view drags; a move it only watches still reaches the tree.</returns>
    internal static bool Move(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        var look = host.Look;
        var layout = view.Layout;
        var bounds = view.Bounds;

        // The tree hears no move the view uses, so the view keeps where the pointer is.
        host.PointerAt = new(windowEvent.X, windowEvent.Y, 0, 0);
        switch (view.Dragging)
        {
            case SheetDrag.Sheets or SheetDrag.Grab:
            {
                view.ScrollX = view.DragScrollX - (windowEvent.X - view.DragX);
                view.ScrollY = view.DragScrollY - (windowEvent.Y - view.DragY);
                ElementSheets.Moved(view);
                return true;
            }

            case SheetDrag.Choose:
            {
                view.Chose(new(view.ChooseStart, ElementSheets.PointNear(view, windowEvent.X, windowEvent.Y), false));

                // A pointer held outside the view scrolls it from frame to frame, so it needs one.
                view.Invalidate(false);
                return true;
            }

            case SheetDrag.Down:
            {
                var bar = ElementSheets.BarDown(look, view);
                var thumb = Thumb(look, view, bar, SheetDrag.Down);
                var travel = Math.Max(1, bar.Height - thumb.Height);
                view.ScrollY = view.DragScrollY + ((windowEvent.Y - view.DragY) * (layout.ExtentHeight - bounds.Height) / travel);
                ElementSheets.Moved(view);
                return true;
            }

            case SheetDrag.Across:
            {
                var bar = ElementSheets.BarAcross(look, view);
                var thumb = Thumb(look, view, bar, SheetDrag.Across);
                var travel = Math.Max(1, bar.Width - thumb.Width);
                view.ScrollX = view.DragScrollX + ((windowEvent.X - view.DragX) * (layout.ExtentWidth - bounds.Width) / travel);
                ElementSheets.Moved(view);
                return true;
            }

            default:
            {
                var at = ElementSheets.PointAt(view, windowEvent.X, windowEvent.Y) with { Held = windowEvent.Held };
                if (view.Overlay?.Handle(windowEvent, at) != true)
                {
                    view.HoverOver(at);
                }

                return false;
            }
        }
    }

    /// <summary>Ends a drag, or gives the release to the overlay.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The release.</param>
    /// <returns><see langword="true"/> when the view used it.</returns>
    internal static bool Release(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        if (host.Pressed == view)
        {
            host.Pressed = null;
        }

        if (view.Dragging == SheetDrag.None)
        {
            _ = view.Overlay?.Handle(windowEvent, ElementSheets.PointAt(view, windowEvent.X, windowEvent.Y));
            return true;
        }

        // A drag of or over the sheets that never left the press is a click on the point under it; a drag that chose ends its span.
        var dragged = view.Dragging;
        var isStill = Math.Abs(windowEvent.X - view.DragX) <= ClickSlop && Math.Abs(windowEvent.Y - view.DragY) <= ClickSlop;
        view.Dragging = SheetDrag.None;

        // A press after a drag starts a new count, so it is never taken for a double click.
        view.LastPress = isStill ? view.LastPress : view.LastPress with { At = 0 };
        view.Invalidate(false);
        if (isStill && dragged is SheetDrag.Sheets or SheetDrag.Choose)
        {
            view.Clicked(Pressed(view, ElementSheets.PointAt(view, windowEvent.X, windowEvent.Y)));
        }
        else if (dragged == SheetDrag.Choose)
        {
            view.Chose(new(view.ChooseStart, ElementSheets.PointNear(view, windowEvent.X, windowEvent.Y), true));
        }

        return true;
    }

    /// <summary>
    /// Takes Space while a drag with the main button chooses: held, it makes the drag move the sheets, and let go without one it scrolls a
    /// view's height on, or back with Shift.
    /// </summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The key event.</param>
    /// <returns><see langword="true"/> when the key was taken.</returns>
    internal static bool Space(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        if (windowEvent.Key != Key.Space)
        {
            return false;
        }

        if (windowEvent.Kind == WindowEventKind.KeyDown)
        {
            if (view.PointerMode != SheetPointerMode.Choose || (windowEvent.Held & KeyModifiers.Control) != 0)
            {
                return false;
            }

            view.IsSpaceUsed &= view.IsSpaceHeld;
            view.IsSpaceHeld = true;
            view.Invalidate(false);
            return true;
        }

        if (!view.IsSpaceHeld)
        {
            return false;
        }

        view.IsSpaceHeld = false;
        view.Invalidate(false);
        return view.IsSpaceUsed || ElementSheets.Key(host, view, Key.Space, windowEvent.Held);
    }

    /// <summary>Starts a drag on the sheets: a grab, or what the overlay or the pointer mode makes of the main button.</summary>
    /// <param name="host">The host.</param>
    /// <param name="view">The view.</param>
    /// <param name="windowEvent">The press.</param>
    private static void StartOnSheets(ElementHost host, SheetView view, in WindowEvent windowEvent)
    {
        if (view.IsSpaceHeld || (windowEvent.Buttons & PointerButtons.Middle) != 0)
        {
            view.IsSpaceUsed = true;
            view.Dragging = SheetDrag.Grab;
            return;
        }

        view.LastPress = Next(host, view.LastPress, windowEvent);
        var at = Pressed(view, ElementSheets.PointAt(view, windowEvent.X, windowEvent.Y));
        if (view.Overlay?.Handle(windowEvent, at) == true)
        {
            return;
        }

        var isChoosing = view.PointerMode == SheetPointerMode.Choose;
        view.Dragging = isChoosing ? SheetDrag.Choose : SheetDrag.Sheets;
        view.ChooseStart = isChoosing ? at : default;
    }

    /// <summary>Gets the press after another, counted with it when it comes soon enough in the same place.</summary>
    /// <param name="host">The host, whose clock times it.</param>
    /// <param name="last">The press before, or the default for none.</param>
    /// <param name="windowEvent">The press event.</param>
    /// <returns>The press.</returns>
    private static SheetPress Next(ElementHost host, in SheetPress last, in WindowEvent windowEvent)
    {
        var now = host.Time.GetTimestamp();
        var isRepeat = last.At != 0
            && host.Time.GetElapsedTime(last.At, now) <= RepeatTime
            && Math.Abs(windowEvent.X - last.X) <= ClickSlop
            && Math.Abs(windowEvent.Y - last.Y) <= ClickSlop;
        return new(now, windowEvent.X, windowEvent.Y, isRepeat ? last.Repeats + 1 : 0, windowEvent.Held);
    }

    /// <summary>Gives a point the repeats and the keys of the press that made it.</summary>
    /// <param name="view">The view.</param>
    /// <param name="point">The point.</param>
    /// <returns>The point with them.</returns>
    private static SheetPoint Pressed(SheetView view, in SheetPoint point) => point with { Repeats = view.LastPress.Repeats, Held = view.LastPress.Held };

    /// <summary>Gets whether a window point is on one of a view's scroll bars.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsOnBar(ControlLook look, SheetView view, double x, double y) =>
        ElementSheets.BarDown(look, view).Contains(x, y) || ElementSheets.BarAcross(look, view).Contains(x, y);

    /// <summary>Starts dragging a scroll bar's thumb, or pages towards a press beside it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="at">Where along the bar it was pressed.</param>
    /// <param name="part">Which bar it is, as a drag names it.</param>
    private static void StartBarDrag(ControlLook look, SheetView view, in LayoutRect bar, double at, SheetDrag part)
    {
        var thumb = Thumb(look, view, bar, part);
        var start = part == SheetDrag.Down ? thumb.Y : thumb.X;
        var end = part == SheetDrag.Down ? thumb.Bottom : thumb.Right;
        if (at < start || at > end)
        {
            var page = part == SheetDrag.Down ? view.Bounds.Height : view.Bounds.Width;
            var by = at < start ? -page : page;
            _ = part == SheetDrag.Down ? ElementSheets.ScrollBy(view, 0, by) : ElementSheets.ScrollBy(view, by, 0);
        }

        view.Dragging = part;
    }

    /// <summary>Gets a scroll bar's thumb.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="part">Which bar.</param>
    /// <returns>The thumb.</returns>
    private static LayoutRect Thumb(ControlLook look, SheetView view, in LayoutRect bar, SheetDrag part)
    {
        var layout = view.Layout;
        return part == SheetDrag.Down
            ? ScrollPainter.ThumbBounds(look, bar, view.ScrollY / Math.Max(1, layout.ExtentHeight), view.Bounds.Height / Math.Max(1, layout.ExtentHeight))
            : ScrollPainter.ThumbBounds(look, bar, view.ScrollX / Math.Max(1, layout.ExtentWidth), view.Bounds.Width / Math.Max(1, layout.ExtentWidth));
    }
}
