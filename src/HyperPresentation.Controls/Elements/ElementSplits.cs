// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>Works out how the room of a split view is shared between its panes.</summary>
internal static class ElementSplits
{
    /// <summary>
    /// Gets the size of the first pane. A fixed pane keeps the size it had when its place was last set or dragged, and the split view's
    /// position follows it; it gives way only while there is too little room, and takes its size back after.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="split">The split view.</param>
    /// <param name="room">The room for both panes.</param>
    /// <returns>The size, in device pixels.</returns>
    internal static double Lead(ControlLook look, SplitView split, double room)
    {
        var least = Math.Min(room * Ink.Half, look.Metrics.ButtonMinWidth);
        if (split.FixedPane == SplitPane.None || room <= 0)
        {
            return Within(room * split.Position, least, room);
        }

        var scale = look.Metrics.DisplayScale;
        split.Room = room / scale;
        var isFirst = split.FixedPane == SplitPane.First;
        if (double.IsNaN(split.KeptSize))
        {
            split.KeptSize = room * (isFirst ? split.Position : 1 - split.Position) / scale;
        }

        var kept = split.KeptSize * scale;
        var lead = Within(isFirst ? kept : room - kept, least, room);
        split.Follow(lead / room);
        return lead;
    }

    /// <summary>Keeps a pane's size between the least of both panes, in whole pixels.</summary>
    /// <param name="size">The size.</param>
    /// <param name="least">The least either pane has.</param>
    /// <param name="room">The room for both.</param>
    /// <returns>The size to use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Within(double size, double least, double room) => Math.Round(Math.Clamp(size, least, room - least));
}
