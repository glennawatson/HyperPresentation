// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Notices, as elements are drawn, which of them show the end of their content. They are told once the frame is done, as what
/// they do then changes elements.
/// </summary>
internal static class ElementEnds
{
    /// <summary>Watches for the end of rows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="rows">The rows' element.</param>
    /// <param name="last">The last row drawn, or -1.</param>
    /// <param name="shown">How many rows are in view.</param>
    /// <param name="count">How many rows there are.</param>
    /// <param name="items">How many items they show.</param>
    internal static void Watch(ElementHost host, IEndRows rows, int last, int shown, int count, int items)
    {
        var ahead = rows.LoadAheadRows > 0 ? rows.LoadAheadRows : shown;
        if (!rows.EndWatch.IsDue(count - 1 - last, ahead, items, items))
        {
            return;
        }

        host.NearEnds.Add(rows.EndWatch);
    }

    /// <summary>Watches for the end of a panel's children, which are near when less than another view of them is left.</summary>
    /// <param name="host">The host.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="watch">What keeps watch.</param>
    internal static void Watch(ElementHost host, IElement panel, EndWatch watch)
    {
        var view = host.Clip.Width > 0 ? host.Clip : host.Viewport;
        var bounds = panel.Bounds;
        var below = (bounds.Bottom - view.Bottom) / Math.Max(1, view.Height);
        var beside = (bounds.Right - view.Right) / Math.Max(1, view.Width);
        var items = panel is IPanel { Children.Count: var count } ? count : 0;
        if (!watch.IsDue(Math.Max(below, beside), 1, items, items))
        {
            return;
        }

        host.NearEnds.Add(watch);
    }

    /// <summary>Watches for the end of a scrolled view.</summary>
    /// <param name="host">The host.</param>
    /// <param name="scroll">The view.</param>
    /// <param name="shown">The box its content is seen through.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Watch(ElementHost host, ScrollView scroll, in LayoutRect shown)
    {
        if (!scroll.EndWatch.IsDue(scroll.Extent - scroll.Scroll - shown.Height, shown.Height, scroll.Extent, scroll.Children.Count))
        {
            return;
        }

        host.NearEnds.Add(scroll.EndWatch);
    }

    /// <summary>Tells the elements whose end was near in the frame just drawn.</summary>
    /// <param name="host">The host.</param>
    internal static void Tell(ElementHost host)
    {
        var near = host.NearEnds;
        for (var i = 0; i < near.Count; i++)
        {
            near[i].Tell();
        }

        near.Clear();
    }
}
