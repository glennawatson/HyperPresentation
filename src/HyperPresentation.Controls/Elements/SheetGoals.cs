// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Takes a <see cref="SheetView"/> to the places code asks for, and works out the place it is at.</summary>
internal static class SheetGoals
{
    /// <summary>How far down the view an area is put.</summary>
    private const double AreaShare = 1.0 / 3.0;

    /// <summary>Scrolls a view to a place. The sheets must be laid out; a place on no sheet is left.</summary>
    /// <param name="view">The view.</param>
    /// <param name="goal">The place.</param>
    internal static void Go(SheetView view, in SheetGoal goal)
    {
        var layout = view.Layout;
        var sheet = goal.Area?.Sheet ?? goal.Spot.Sheet;
        if ((uint)sheet >= (uint)layout.Count)
        {
            return;
        }

        var box = layout.BoundsOf(sheet);
        if (goal.Area is not { } area)
        {
            ToSpot(view, box, goal.Spot.Down);
        }
        else
        {
            ToArea(view, layout.PlaceOf(sheet).ToWindow(new(area.X, area.Y, area.Width, area.Height)), goal.IsGentle);
        }

        ElementSheets.KeepOnSheet(view, sheet);
        view.Arrived(sheet);
    }

    /// <summary>Works out which sheet is at the top of a view and how far down it that is.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The place, on sheet -1 while the view has no sheets.</returns>
    internal static SheetSpot SpotOf(SheetView view)
    {
        var layout = view.Layout;
        var margin = layout.Options.Margin;
        var top = view.ScrollY + margin;

        // The current sheet stands for its whole row, so two sheets side by side do not take turns as the reader's place.
        var current = Math.Min(view.CurrentSheet, layout.Count - 1);
        var nearest = layout.IsRow ? current : layout.NearestTo(view.ScrollX + margin, top);
        if ((uint)nearest >= (uint)layout.Count)
        {
            return new(-1, 0);
        }

        var box = layout.BoundsOf(nearest);
        if (Math.Abs(layout.BoundsOf(current).Y - box.Y) < 1)
        {
            nearest = current;
            box = layout.BoundsOf(current);
        }

        return new(nearest, Math.Clamp((top - box.Y) / Math.Max(1, box.Height), 0, 1));
    }

    /// <summary>Puts a place on a sheet at the top of the view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="box">The sheet in the layout.</param>
    /// <param name="down">How far down it.</param>
    private static void ToSpot(SheetView view, in LayoutRect box, double down)
    {
        var options = view.Layout.Options;
        if (view.Layout.IsRow)
        {
            view.ScrollX = options.IsRightToLeft ? box.Right + options.Margin - view.Bounds.Width : box.X - options.Margin;
        }

        view.ScrollY = box.Y + (box.Height * (double.IsFinite(down) ? Math.Clamp(down, 0, 1) : 0)) - options.Margin;
    }

    /// <summary>Brings an area into view: a third of the way down, or with the least scrolling.</summary>
    /// <param name="view">The view.</param>
    /// <param name="place">The area in the layout.</param>
    /// <param name="isGentle">Whether to scroll no more than it takes.</param>
    private static void ToArea(SheetView view, in LayoutRect place, bool isGentle)
    {
        var bounds = view.Bounds;
        var margin = view.Layout.Options.Margin;
        view.ScrollX = Least(view.ScrollX, bounds.Width, place.X, place.Right, margin);
        view.ScrollY = isGentle ? Least(view.ScrollY, bounds.Height, place.Y, place.Bottom, margin) : place.Y - (bounds.Height * AreaShare);
    }

    /// <summary>Gets the scroll nearest to the one now that shows a stretch with a margin round it.</summary>
    /// <param name="scroll">The scroll now.</param>
    /// <param name="length">The length of the view.</param>
    /// <param name="start">Where the stretch starts.</param>
    /// <param name="end">Where it ends.</param>
    /// <param name="margin">The margin.</param>
    /// <returns>The scroll; a stretch too long for the view shows from its start.</returns>
    private static double Least(double scroll, double length, double start, double end, double margin)
    {
        if (start >= scroll && end <= scroll + length)
        {
            return scroll;
        }

        return end > scroll + length && end - start + margin + margin <= length ? end + margin - length : start - margin;
    }
}
