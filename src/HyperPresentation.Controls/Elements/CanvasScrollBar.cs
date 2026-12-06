// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>The geometry and range of one virtual canvas scroll bar.</summary>
/// <param name="Bounds">The track in window coordinates.</param>
/// <param name="Axis">The direction it scrolls.</param>
/// <param name="Extent">The content length.</param>
/// <param name="Shown">The viewport length.</param>
/// <param name="Offset">The current scroll offset.</param>
[DebuggerDisplay("CanvasScrollBar {Axis}: {Offset} of {Extent}")]
internal readonly record struct CanvasScrollBar(LayoutRect Bounds, Orientation Axis, double Extent, double Shown, double Offset)
{
    /// <summary>Gets the bar from the space left outside the content viewport.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="axis">The bar's axis.</param>
    /// <returns>The bar, with an empty track when it does not fit or is not needed.</returns>
    internal static CanvasScrollBar From(Canvas canvas, Orientation axis)
    {
        var bounds = canvas.Bounds;
        var scroll = canvas.Scroll;
        var width = scroll.Viewport.Width;
        var height = scroll.Viewport.Height;
        return axis == Orientation.Vertical
            ? new(new(bounds.X + width, bounds.Y, bounds.Width - width, height), axis, scroll.Extent.Height, height, scroll.Y)
            : new(new(bounds.X, bounds.Y + height, width, bounds.Height - height), axis, scroll.Extent.Width, width, scroll.X);
    }

    /// <summary>Returns the thumb geometry used by both drawing and hit testing.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The thumb, or an empty box when there is no usable track.</returns>
    internal LayoutRect Thumb(ControlLook look) => Extent > Shown && Length(Bounds) > 0
        ? ScrollPainter.ThumbBounds(look, Bounds, Offset / Extent, Shown / Extent, Axis == Orientation.Vertical)
        : default;

    /// <summary>Returns a point's coordinate along this bar.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <returns>The coordinate along the bar.</returns>
    internal double Position(double x, double y) => Axis == Orientation.Vertical ? y : x;

    /// <summary>Returns the length along this bar.</summary>
    /// <param name="box">The box to measure.</param>
    /// <returns>The length along the bar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal double Length(in LayoutRect box) => Position(box.Width, box.Height);
}
