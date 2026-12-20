// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Turns a press and a drag on a scroll bar into how far its content is scrolled.</summary>
internal static class ScrollThumbs
{
    /// <summary>Gets how far into a thumb a press landed.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="thumb">Its thumb.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns>The distance, or <see langword="null"/> for a press on the track.</returns>
    internal static double? Grab(in CanvasScrollBar bar, in LayoutRect thumb, double x, double y)
    {
        if (!thumb.Contains(x, y))
        {
            return null;
        }

        // Use the unrounded thumb position so a stationary pointer cannot move the content.
        var travel = bar.Length(bar.Bounds) - bar.Length(thumb);
        return bar.Position(x, y) - bar.Position(bar.Bounds.X, bar.Bounds.Y) - (bar.Offset / (bar.Extent - bar.Shown) * travel);
    }

    /// <summary>Gets the offset that keeps a held thumb under the pointer, even when the pointer is outside the bar.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="thumb">Its thumb.</param>
    /// <param name="grab">How far into the thumb the pointer took it.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns>The offset, between the start of the content and its end.</returns>
    internal static double Follow(in CanvasScrollBar bar, in LayoutRect thumb, double grab, double x, double y)
    {
        var travel = bar.Length(bar.Bounds) - bar.Length(thumb);
        if (travel <= 0)
        {
            return bar.Offset;
        }

        var share = (bar.Position(x, y) - bar.Position(bar.Bounds.X, bar.Bounds.Y) - grab) / travel;
        return Math.Clamp(share, 0, 1) * (bar.Extent - bar.Shown);
    }

    /// <summary>Gets the offset a page towards a press on the track.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="thumb">Its thumb.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    /// <returns>The offset, which may be past either end of the content.</returns>
    internal static double Page(in CanvasScrollBar bar, in LayoutRect thumb, double x, double y) =>
        bar.Offset + (bar.Position(x, y) < bar.Position(thumb.X, thumb.Y) ? -bar.Shown : bar.Shown);
}
