// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>One scroll bar of a list, a view of rows or a scrolled view, as it is drawn and as the pointer finds it.</summary>
/// <param name="Element">What the bar scrolls.</param>
/// <param name="Track">Where the bar is, and the range it scrolls.</param>
/// <param name="Options">When the bar shows and the shortest its thumb gets.</param>
[DebuggerDisplay("ElementScrollBar {Track.Axis}: {Track.Offset} of {Track.Extent}")]
internal readonly record struct ElementScrollBar(IElement Element, CanvasScrollBar Track, ScrollBarOptions Options)
{
    /// <summary>Gets whether the bar runs down rather than across.</summary>
    internal bool IsVertical => Track.Axis == Orientation.Vertical;

    /// <summary>Gets whether the pointer can scroll with the bar: it shows, and there is more content than fits.</summary>
    internal bool TakesPointer => Track.Extent > Track.Shown && Options.Visibility != ScrollBarVisibility.Hidden;

    /// <summary>Gets the furthest the bar scrolls.</summary>
    internal double Most => Math.Max(0, Track.Extent - Track.Shown);

    /// <summary>Gets the part of the content the view shows.</summary>
    internal ScrollSpan Span => Track.Extent > 0 ? new(Track.Offset / Track.Extent, Track.Shown / Track.Extent, IsVertical) : new(0, 1, IsVertical);

    /// <summary>Gets the thumb's box.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The box.</returns>
    internal LayoutRect Thumb(ControlLook look)
    {
        var span = Span;
        return ScrollPainter.ThumbBounds(look, Track.Bounds, span.Start, span.Length, span.IsVertical, Options.ThumbSize);
    }
}
