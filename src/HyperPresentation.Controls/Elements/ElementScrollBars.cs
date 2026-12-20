// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The scroll bars of lists, views of rows and scrolled views: where they are, how they are drawn, and how the pointer drags a thumb,
/// pages along a track and lights a bar. Drawing and the pointer use the same box, so a bar is always where it looks to be.
/// </summary>
internal static class ElementScrollBars
{
    /// <summary>A scroll change too small to see, in device pixels.</summary>
    private const double Still = 0.01;

    /// <summary>Gets one of an element's scroll bars.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="axis">Which bar.</param>
    /// <returns>The bar, or <see langword="null"/> for an element that does not scroll that way.</returns>
    internal static ElementScrollBar? Of(ControlLook look, IElement element, Orientation axis) => element switch
    {
        ScrollView view => OfView(look, view, axis),
        ListView list when axis == Orientation.Vertical => OfRows(
            look,
            list,
            ListPainter.RowArea(look, list.Bounds),
            new(list.Items.Count * (double)look.Metrics.RowHeight, list.Scroll),
            new(list.BarVisibility, list.ThumbSize)),
        IRowView rows when axis == Orientation.Vertical => OfRowView(look, rows),
        _ => null,
    };

    /// <summary>Finds the scroll bar under a point.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The control under the point, or <see langword="null"/> over a gap between controls.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The bar, or <see langword="null"/>.</returns>
    internal static ElementScrollBar? At(ElementHost host, IElement? hit, double x, double y)
    {
        ElementScrollBar? found = null;
        var root = host.InputRoot;
        for (var at = hit ?? ElementScrolling.ScrolledAt(root, x, y); at is not null; at = at == root ? null : at.Parent)
        {
            // A view's bar is over its content, so the outermost bar under the point is the one seen there.
            found = Under(host.Look, at, Orientation.Vertical, x, y) ?? Under(host.Look, at, Orientation.Horizontal, x, y) ?? found;
        }

        return found is { } bar && ElementInput.IsUsable(bar.Element) ? bar : null;
    }

    /// <summary>Scrolls an element.</summary>
    /// <param name="bar">The bar to scroll by.</param>
    /// <param name="offset">How far in to scroll; an offset past either end stops there.</param>
    /// <returns><see langword="true"/> when the element scrolled.</returns>
    internal static bool ScrollTo(in ElementScrollBar bar, double offset)
    {
        var next = Math.Clamp(offset, 0, bar.Most);
        if (Math.Abs(next - bar.Track.Offset) < Still)
        {
            return false;
        }

        switch (bar.Element)
        {
            case ListView list:
            {
                list.Scroll = next;
                break;
            }

            case IRowView rows:
            {
                rows.RowViewState.Scroll = next;
                break;
            }

            case ScrollView view when bar.IsVertical:
            {
                view.Scroll = next;
                break;
            }

            case ScrollView view:
            {
                view.ScrollAcross = next;
                break;
            }
        }

        // A scrolled view places its content again; rows only draw again.
        bar.Element.Invalidate(bar.Element is ScrollView);
        return true;
    }

    /// <summary>Takes a press on a scroll bar: holds the thumb under it, or scrolls a page towards a press on the track.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The control under the press, or <see langword="null"/>.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/> when the press was on a bar, so nothing under the bar is pressed.</returns>
    internal static bool Press(ElementHost host, IElement? hit, double x, double y)
    {
        host.HeldBar = null;
        if (At(host, hit, x, y) is not { } bar)
        {
            return false;
        }

        var thumb = bar.Thumb(host.Look);
        var grab = ScrollThumbs.Grab(bar.Track, thumb, x, y);
        ScrollBarPart part = new(bar.Element, bar.Track.Axis);
        _ = Light(host, part);
        host.HeldBar = new(part, grab);
        host.Pressed = bar.Element;
        if (grab is null)
        {
            _ = ScrollTo(bar, ScrollThumbs.Page(bar.Track, thumb, x, y));
        }

        host.Invalidate(false);
        return true;
    }

    /// <summary>Moves a held thumb with the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> while a bar is held, so nothing under the pointer is lit.</returns>
    internal static bool Drag(ElementHost host, double x, double y)
    {
        if (host.HeldBar is not { } held || host.Pressed != held.Part.Element)
        {
            return false;
        }

        if (held.Grab is { } grab && ElementInput.IsUsable(held.Part.Element) && Of(host.Look, held.Part.Element, held.Part.Axis) is { } bar)
        {
            _ = ScrollTo(bar, ScrollThumbs.Follow(bar.Track, bar.Thumb(host.Look), grab, x, y));
        }

        return true;
    }

    /// <summary>Lets go of a held bar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="pressed">The control the press that ended was on.</param>
    /// <returns><see langword="true"/> when the press was on one of its bars, so it is not a click.</returns>
    internal static bool Release(ElementHost host, IElement pressed)
    {
        var held = host.HeldBar;
        host.HeldBar = null;
        if (held?.Part.Element != pressed)
        {
            return false;
        }

        host.Invalidate(false);
        return true;
    }

    /// <summary>Lights the scroll bar under the pointer, in place of the row or control it is drawn over.</summary>
    /// <param name="host">The host.</param>
    /// <param name="hit">The control under the pointer, or <see langword="null"/>.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns>Whether the bar lit changed, or <see langword="null"/> when the pointer is on no bar.</returns>
    internal static bool? Hover(ElementHost host, IElement? hit, double x, double y)
    {
        if (At(host, hit, x, y) is { } bar)
        {
            return Light(host, new(bar.Element, bar.Track.Axis));
        }

        if (host.LitBar is not null)
        {
            host.LitBar = null;
            host.Invalidate(false);
        }

        return null;
    }

    /// <summary>Draws one of an element's scroll bars.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <param name="axis">Which bar.</param>
    internal static void Draw(IFramePass pass, ElementHost host, IElement element, Orientation axis)
    {
        if (Of(host.Look, element, axis) is { } bar)
        {
            ScrollPainter.Draw(pass, host.Look, bar.Track.Bounds, bar.Span, StateOf(host, element, axis), bar.Options);
        }
    }

    /// <summary>Gets whether a bar is held or pointed at.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">What the bar scrolls.</param>
    /// <param name="axis">Which bar.</param>
    /// <returns>The state to draw it in.</returns>
    internal static ControlState StateOf(ElementHost host, IElement element, Orientation axis)
    {
        ScrollBarPart part = new(element, axis);
        if (host.Pressed == element && host.HeldBar?.Part == part)
        {
            return ControlState.Pressed;
        }

        return host.Hovered == element && host.LitBar == part ? ControlState.Hovered : ControlState.None;
    }

    /// <summary>Lights a bar, and puts out what was lit before.</summary>
    /// <param name="host">The host.</param>
    /// <param name="part">The bar.</param>
    /// <returns><see langword="true"/> when it was not lit already.</returns>
    private static bool Light(ElementHost host, in ScrollBarPart part)
    {
        if (host.LitBar == part && host.Hovered == part.Element)
        {
            return false;
        }

        ElementInput.LeaveHovered(host);
        host.Hovered = part.Element;
        host.LitBar = part;
        host.ToolTipShown = false;
        host.Invalidate(false);
        return true;
    }

    /// <summary>Gets one of an element's bars when it is under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="axis">Which bar.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The bar, or <see langword="null"/>.</returns>
    private static ElementScrollBar? Under(ControlLook look, IElement element, Orientation axis, double x, double y) =>
        Of(look, element, axis) is { TakesPointer: true } bar && bar.Track.Bounds.Contains(x, y) ? bar : null;

    /// <summary>Gets one of a scrolled view's bars.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="axis">Which bar.</param>
    /// <returns>The bar.</returns>
    private static ElementScrollBar OfView(ControlLook look, ScrollView view, Orientation axis)
    {
        var bounds = view.Bounds;
        var shown = ElementLayout.ScrolledArea(look, view, bounds);
        var width = look.Metrics.ScrollBarWidth;
        CanvasScrollBar track = axis == Orientation.Vertical
            ? new(new(bounds.Right - width, bounds.Y, width, shown.Height), axis, view.Extent, shown.Height, view.Scroll)
            : new(new(bounds.X, bounds.Bottom - width, shown.Width, width), axis, view.ExtentAcross, shown.Width, view.ScrollAcross);
        return new(view, track, new(view.BarVisibility, view.ThumbSize));
    }

    /// <summary>Gets the bar of a tree, a table or a view of tiles.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The bar.</returns>
    private static ElementScrollBar OfRowView(ControlLook look, IRowView view)
    {
        // The area comes first, as it settles how many tiles fit across and so how many rows there are.
        var area = ElementRows.RowArea(look, view);
        var state = view.RowViewState;
        return OfRows(look, view, area, new(view.RowCount * ElementRows.RowHeight(look, view), state.Scroll), new(state.BarVisibility, state.ThumbSize));
    }

    /// <summary>Gets the bar at the edge of a box of rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">What holds the rows.</param>
    /// <param name="area">The rows' box.</param>
    /// <param name="rows">How tall the rows are and how far they are scrolled.</param>
    /// <param name="options">When the bar shows and the shortest its thumb gets.</param>
    /// <returns>The bar.</returns>
    private static ElementScrollBar OfRows(ControlLook look, IElement element, in LayoutRect area, in ScrolledRows rows, in ScrollBarOptions options)
    {
        var width = look.Metrics.ScrollBarWidth;
        return new(element, new(new(area.Right - width, area.Y, width, area.Height), Orientation.Vertical, rows.Height, area.Height, rows.Offset), options);
    }

    /// <summary>The range of a box of rows.</summary>
    /// <param name="Height">How tall all the rows are.</param>
    /// <param name="Offset">How far they are scrolled.</param>
    private readonly record struct ScrolledRows(double Height, double Offset);
}
