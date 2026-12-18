// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Elements;

/// <summary>Keeps virtual canvas scrolling and its bars in device pixels without laying out the content.</summary>
public static class ElementCanvasScrolling
{
    /// <summary>The rows one notch of the wheel scrolls.</summary>
    private const int RowsPerNotch = 3;

    /// <summary>Updates the viewport and clamps both axes when the bounds or extent changes.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="extent">The full content size; a side that is not a positive finite number counts as nothing.</param>
    /// <returns>Whether the state changed.</returns>
    public static bool Resize(Canvas canvas, ControlSize extent)
    {
        var width = Math.Max(0, canvas.Bounds.Width);
        var height = Math.Max(0, canvas.Bounds.Height);
        var bar = canvas.ScrollBarWidth;
        extent = new(Length(extent.Width), Length(extent.Height));
        var across = extent.Width > width;
        var down = extent.Height > height - (across ? bar : 0);
        across |= extent.Width > width - (down ? bar : 0);
        return canvas.SetScrollState(Clamp(new(
            extent,
            new(Math.Max(0, width - (down ? bar : 0)), Math.Max(0, height - (across ? bar : 0))),
            canvas.Scroll.X,
            canvas.Scroll.Y)));
    }

    /// <summary>Moves both axes within the current extent.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="x">The new horizontal offset; not-a-number leaves it where it is.</param>
    /// <param name="y">The new vertical offset; not-a-number leaves it where it is.</param>
    /// <returns>Whether the offset changed.</returns>
    public static bool MoveTo(Canvas canvas, double x, double y)
    {
        if (!canvas.SetScrollState(Clamp(canvas.Scroll with { X = double.IsNaN(x) ? canvas.Scroll.X : x, Y = double.IsNaN(y) ? canvas.Scroll.Y : y })))
        {
            return false;
        }

        canvas.Redraw();
        return true;
    }

    /// <summary>Returns the canvas box available to the app, excluding its scroll bars.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The viewport in window coordinates.</returns>
    public static LayoutRect VisibleBox(Canvas canvas) => canvas.HasScrollExtent
        ? canvas.Bounds with { Width = canvas.Scroll.Viewport.Width, Height = canvas.Scroll.Viewport.Height }
        : canvas.Bounds;

    /// <summary>Handles unclaimed scrolling from the wheel or the focused canvas's navigation keys.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The input.</param>
    /// <returns>Whether it scrolled.</returns>
    public static bool Navigate(ElementHost host, Canvas canvas, in WindowEvent windowEvent)
    {
        var line = (double)host.Look.Metrics.RowHeight;
        if (windowEvent.Kind == WindowEventKind.Scrolled && windowEvent.Held is KeyModifiers.None or KeyModifiers.Shift)
        {
            var step = line * RowsPerNotch / WindowEvent.ScrollNotch;
            var across = windowEvent.Held == KeyModifiers.Shift && windowEvent.X == 0;
            var scroll = canvas.Scroll;
            return MoveTo(canvas, scroll.X - (step * (across ? windowEvent.Y : windowEvent.X)), scroll.Y - (across ? 0 : step * windowEvent.Y));
        }

        if (windowEvent.Kind != WindowEventKind.KeyDown || windowEvent.Held != KeyModifiers.None || !KeyScroll(canvas, windowEvent.Key, line))
        {
            return false;
        }

        host.FocusVisible = true;
        canvas.Redraw();
        return true;
    }

    /// <summary>Claims bar presses and captured drags before the canvas content sees the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The input.</param>
    /// <param name="usable">Whether the canvas can start a new press.</param>
    /// <returns>Whether to keep the event from the content.</returns>
    public static bool OfferPointer(ElementHost host, Canvas canvas, in WindowEvent windowEvent, bool usable) => windowEvent.Kind switch
    {
        WindowEventKind.PointerDown when usable => Press(host, canvas, windowEvent),
        WindowEventKind.PointerMoved when usable || (host.Pressed == canvas && canvas.BarPress is not null) => Move(host, canvas, windowEvent, usable),
        WindowEventKind.PointerUp when usable || host.Pressed == canvas => Release(host, canvas, windowEvent),
        _ => false,
    };

    /// <summary>Draws the overflow bars outside the content's clip.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    public static void Draw(IFramePass pass, ElementHost host, Canvas canvas)
    {
        DrawBar(pass, host, canvas, Orientation.Vertical);
        DrawBar(pass, host, canvas, Orientation.Horizontal);
    }

    /// <summary>Makes a side of the content a length the scrolling can work with.</summary>
    /// <param name="value">The side asked for.</param>
    /// <returns>The side, or nothing when it is not a positive finite number.</returns>
    private static double Length(double value) => double.IsFinite(value) && value > 0 ? value : 0;

    /// <summary>Clamps the origin to the available travel on each axis.</summary>
    /// <param name="state">The requested state.</param>
    /// <returns>The clamped state.</returns>
    private static CanvasScrollState Clamp(in CanvasScrollState state) => state with
    {
        X = Math.Clamp(state.X, 0, Math.Max(0, state.Extent.Width - state.Viewport.Width)),
        Y = Math.Clamp(state.Y, 0, Math.Max(0, state.Extent.Height - state.Viewport.Height)),
    };

    /// <summary>Moves in lines or pages, or to the first or last vertical position.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="key">The navigation key.</param>
    /// <param name="line">The arrow step.</param>
    /// <returns>Whether it scrolled.</returns>
    private static bool KeyScroll(Canvas canvas, Key key, double line)
    {
        var scroll = canvas.Scroll;
        return key switch
        {
            Key.Left => MoveTo(canvas, scroll.X - line, scroll.Y),
            Key.Right => MoveTo(canvas, scroll.X + line, scroll.Y),
            Key.Up => MoveTo(canvas, scroll.X, scroll.Y - line),
            Key.Down => MoveTo(canvas, scroll.X, scroll.Y + line),
            Key.PageUp => MoveTo(canvas, scroll.X, scroll.Y - scroll.Viewport.Height),
            Key.PageDown => MoveTo(canvas, scroll.X, scroll.Y + scroll.Viewport.Height),
            Key.Home => MoveTo(canvas, scroll.X, 0),
            Key.End => MoveTo(canvas, scroll.X, scroll.Extent.Height),
            _ => false,
        };
    }

    /// <summary>Starts a thumb drag or scrolls by a page when the track is pressed.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The press.</param>
    /// <returns>Whether the press landed outside the content on a bar.</returns>
    private static bool Press(ElementHost host, Canvas canvas, in WindowEvent windowEvent)
    {
        if ((windowEvent.Buttons & PointerButtons.Left) == 0)
        {
            return false;
        }

        canvas.BarPress = null;
        if (BarAt(canvas, windowEvent.X, windowEvent.Y) is not { } axis)
        {
            return false;
        }

        var bar = CanvasScrollBar.From(canvas, axis);
        var thumb = bar.Thumb(host.Look);
        var point = bar.Position(windowEvent.X, windowEvent.Y);
        var start = bar.Position(thumb.X, thumb.Y);
        if (thumb.Contains(windowEvent.X, windowEvent.Y))
        {
            // Use the unrounded thumb position so a stationary pointer cannot move the content.
            var travel = bar.Length(bar.Bounds) - bar.Length(thumb);
            var origin = bar.Position(bar.Bounds.X, bar.Bounds.Y);
            var grab = point - origin - ((bar.Offset / (bar.Extent - bar.Shown)) * travel);
            canvas.BarPress = new(axis, grab);
        }
        else
        {
            canvas.BarPress = new(axis, null);
            SetOffset(canvas, axis, bar.Offset + (point < start ? -bar.Shown : bar.Shown));
        }

        canvas.Redraw();
        return true;
    }

    /// <summary>Moves a dragged thumb or tracks hover without sending bar positions to the content.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The pointer movement.</param>
    /// <param name="usable">Whether the drag can still change the offset.</param>
    /// <returns>Whether to withhold the movement from content.</returns>
    private static bool Move(ElementHost host, Canvas canvas, in WindowEvent windowEvent, bool usable)
    {
        if (host.Pressed == canvas)
        {
            if (canvas.BarPress is not { } press)
            {
                return false;
            }

            if (press.ThumbGrab is { } grab && usable)
            {
                Drag(host.Look, canvas, press.Axis, grab, windowEvent);
            }

            return true;
        }

        var hit = BarAt(canvas, windowEvent.X, windowEvent.Y);
        if (hit != BarAt(canvas, host.PointerAt.X, host.PointerAt.Y))
        {
            canvas.Redraw();
        }

        return hit is not null;
    }

    /// <summary>Moves a thumb so the original grab point follows the pointer, even outside the bar.</summary>
    /// <param name="look">The look.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="axis">The bar's axis.</param>
    /// <param name="grab">The grab point relative to the thumb.</param>
    /// <param name="windowEvent">The pointer movement.</param>
    private static void Drag(ControlLook look, Canvas canvas, Orientation axis, double grab, in WindowEvent windowEvent)
    {
        var bar = CanvasScrollBar.From(canvas, axis);
        var travel = bar.Length(bar.Bounds) - bar.Length(bar.Thumb(look));
        if (travel <= 0)
        {
            return;
        }

        var start = bar.Position(bar.Bounds.X, bar.Bounds.Y);
        var share = Math.Clamp((bar.Position(windowEvent.X, windowEvent.Y) - start - grab) / travel, 0, 1);
        SetOffset(canvas, axis, share * (bar.Extent - bar.Shown));
    }

    /// <summary>Ends a bar press without sending an unmatched release to the content.</summary>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="windowEvent">The release.</param>
    /// <returns>Whether to withhold the release from the content.</returns>
    private static bool Release(ElementHost host, Canvas canvas, in WindowEvent windowEvent)
    {
        if (host.Pressed != canvas)
        {
            return BarAt(canvas, windowEvent.X, windowEvent.Y) is not null;
        }

        if (canvas.BarPress is null)
        {
            return false;
        }

        if ((windowEvent.Buttons & PointerButtons.Left) != 0)
        {
            canvas.BarPress = null;
            canvas.Redraw();
        }

        return true;
    }

    /// <summary>Finds the bar under the pointer.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="x">The window x position.</param>
    /// <param name="y">The window y position.</param>
    /// <returns>The bar's axis, or null off the bars.</returns>
    private static Orientation? BarAt(Canvas canvas, double x, double y)
    {
        if (CanvasScrollBar.From(canvas, Orientation.Vertical).Bounds.Contains(x, y))
        {
            return Orientation.Vertical;
        }

        return CanvasScrollBar.From(canvas, Orientation.Horizontal).Bounds.Contains(x, y) ? Orientation.Horizontal : null;
    }

    /// <summary>Draws one bar, with its track visible when pointed at or held.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="canvas">The canvas.</param>
    /// <param name="axis">The bar's axis.</param>
    private static void DrawBar(IFramePass pass, ElementHost host, Canvas canvas, Orientation axis)
    {
        var bar = CanvasScrollBar.From(canvas, axis);
        if (bar.Bounds.Width <= 0 || bar.Bounds.Height <= 0 || bar.Extent <= bar.Shown)
        {
            return;
        }

        var pointed = host.Hovered == canvas && bar.Bounds.Contains(host.PointerAt.X, host.PointerAt.Y);
        var held = host.Pressed == canvas && canvas.BarPress?.Axis == axis;
        var hover = pointed ? ControlState.Hovered : ControlState.None;
        ScrollPainter.Draw(pass, host.Look, bar.Bounds, bar.Offset / bar.Extent, bar.Shown / bar.Extent, held ? ControlState.Pressed : hover, axis == Orientation.Vertical);
    }

    /// <summary>Moves only the axis driven by a bar.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="axis">The bar's axis.</param>
    /// <param name="offset">The new offset on that axis.</param>
    private static void SetOffset(Canvas canvas, Orientation axis, double offset)
    {
        var scroll = canvas.Scroll;
        _ = axis == Orientation.Vertical ? MoveTo(canvas, scroll.X, offset) : MoveTo(canvas, offset, scroll.Y);
    }
}
