// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>The scroll bar of a menu taller than its window: drawing it, dragging its thumb and paging along its track.</summary>
internal static class ElementMenuScrolling
{
    /// <summary>Draws a menu's bar when its rows overflow.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu.</param>
    internal static void Draw(IFramePass pass, ElementHost host, OpenMenu open)
    {
        var bar = BarOf(host.Look, open);
        if (bar.Extent <= bar.Shown)
        {
            return;
        }

        var hover = bar.Bounds.Contains(host.PointerAt.X, host.PointerAt.Y) ? ControlState.Hovered : ControlState.None;
        ScrollPainter.Draw(pass, host.Look, bar.Bounds, bar.Offset / bar.Extent, bar.Shown / bar.Extent, open.BarPress is null ? hover : ControlState.Pressed, true);
    }

    /// <summary>Takes a press on a menu's bar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="open">The menu under the press.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns><see langword="true"/> when the press was on the bar.</returns>
    internal static bool Press(ElementHost host, OpenMenu open, double x, double y)
    {
        var bar = BarOf(host.Look, open);
        if (bar.Extent <= bar.Shown || !bar.Bounds.Contains(x, y))
        {
            return false;
        }

        var thumb = bar.Thumb(host.Look);
        var grab = ScrollThumbs.Grab(bar, thumb, x, y);
        open.BarPress = new(Orientation.Vertical, grab);
        if (grab is null)
        {
            ScrollTo(open, bar, ScrollThumbs.Page(bar, thumb, x, y));
        }

        host.Invalidate(false);
        return true;
    }

    /// <summary>Moves the held thumb of an open menu with the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> while a menu's bar is held.</returns>
    internal static bool Drag(ElementHost host, double x, double y)
    {
        if (Held(host) is not { BarPress: { } press } open)
        {
            return false;
        }

        if (press.ThumbGrab is { } grab)
        {
            var bar = BarOf(host.Look, open);
            ScrollTo(open, bar, ScrollThumbs.Follow(bar, bar.Thumb(host.Look), grab, x, y));
            host.Invalidate(false);
        }

        return true;
    }

    /// <summary>Lets go of a menu's bar.</summary>
    /// <param name="host">The host.</param>
    /// <returns><see langword="true"/>, as open menus take every release.</returns>
    internal static bool Release(ElementHost host)
    {
        if (Held(host) is { } open)
        {
            open.BarPress = null;
            host.Invalidate(false);
        }

        return true;
    }

    /// <summary>Gets the menu whose bar is held.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The menu, or <see langword="null"/>.</returns>
    private static OpenMenu? Held(ElementHost host)
    {
        var menus = host.Menus;
        for (var i = 0; i < menus.Count; i++)
        {
            if (menus[i].BarPress is not null)
            {
                return menus[i];
            }
        }

        return null;
    }

    /// <summary>Scrolls a menu, stopping at either end of its rows.</summary>
    /// <param name="open">The menu.</param>
    /// <param name="bar">Its bar.</param>
    /// <param name="offset">How far in to scroll.</param>
    private static void ScrollTo(OpenMenu open, in CanvasScrollBar bar, double offset) => open.Scroll = Math.Clamp(offset, 0, Math.Max(0, bar.Extent - bar.Shown));

    /// <summary>Gets a menu's bar, in the room its rows leave beside them.</summary>
    /// <param name="look">The look.</param>
    /// <param name="open">The menu.</param>
    /// <returns>The bar.</returns>
    private static CanvasScrollBar BarOf(ControlLook look, OpenMenu open)
    {
        var area = ElementMenus.RowsArea(look, open);
        LayoutRect track = new(area.Right, area.Y, Math.Min(look.Metrics.ScrollBarWidth, open.Bounds.Right - area.Right), area.Height);
        return new(track, Orientation.Vertical, open.Extent, area.Height, open.Scroll);
    }
}
