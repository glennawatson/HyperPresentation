// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Finds the grip of a <see cref="SheetMarkKind.Handles"/> mark under a point, and resizes an area as one is dragged, all in sheet units.</summary>
public static class SheetGrips
{
    /// <summary>Half of a length.</summary>
    private const double Half = 0.5;

    /// <summary>How many grips round an area one corner is from the next.</summary>
    private const int GripsToACorner = 2;

    /// <summary>Finds the grip under a point.</summary>
    /// <param name="area">The area.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <param name="reach">How far from a grip's middle still counts as on it, each way.</param>
    /// <returns>The grip, a corner before a side where both are in reach, or <see cref="SheetGrip.None"/>.</returns>
    public static SheetGrip At(in LayoutRect area, double x, double y, double reach)
    {
        var across = Place(x, area.X, area.Right, reach);
        var down = Place(y, area.Y, area.Bottom, reach);
        return down switch
        {
            < 0 => across switch { < 0 => SheetGrip.TopLeft, 0 => SheetGrip.Top, 1 => SheetGrip.TopRight, _ => SheetGrip.None },
            0 => across switch { < 0 => SheetGrip.Left, 1 => SheetGrip.Right, _ => SheetGrip.None },
            1 => across switch { < 0 => SheetGrip.BottomLeft, 0 => SheetGrip.Bottom, 1 => SheetGrip.BottomRight, _ => SheetGrip.None },
            _ => SheetGrip.None,
        };
    }

    /// <summary>Gets where a grip of an area shows when its sheet is turned, so the pointer over it has the shape for the way it drags on screen.</summary>
    /// <param name="grip">The grip.</param>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <returns>The grip in the same place on screen of an area that is not turned.</returns>
    public static SheetGrip Turned(SheetGrip grip, SheetRotation rotation) =>
        grip == SheetGrip.None ? grip : (SheetGrip)((((int)grip - 1 + ((int)rotation * GripsToACorner)) % (int)SheetGrip.Left) + 1);

    /// <summary>Resizes an area as a grip is dragged to a point. The side across from the grip stays where it is.</summary>
    /// <param name="area">The area when the drag began.</param>
    /// <param name="grip">The grip dragged; none leaves the area alone.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <param name="least">The least width and height it may be dragged to, so it is never turned inside out.</param>
    /// <param name="keepsShape">Whether a corner keeps the area's proportions, as dragging with Shift held does.</param>
    /// <returns>The new area.</returns>
    public static LayoutRect Drag(in LayoutRect area, SheetGrip grip, double x, double y, double least, bool keepsShape)
    {
        var across = Across(grip);
        var down = Down(grip);
        var width = Length(area.X, area.Right, x, least, across);
        var height = Length(area.Y, area.Bottom, y, least, down);
        if (keepsShape && across * down != 0 && area.Width > 0 && area.Height > 0)
        {
            // As large as the drag asks for along the longer way.
            var share = Math.Max(width / area.Width, height / area.Height);
            width = area.Width * share;
            height = area.Height * share;
        }

        return new(across < 0 ? area.Right - width : area.X, down < 0 ? area.Bottom - height : area.Y, width, height);
    }

    /// <summary>Gets which upright side a grip moves.</summary>
    /// <param name="grip">The grip.</param>
    /// <returns>-1 for the left, 1 for the right, or 0 for neither.</returns>
    private static int Across(SheetGrip grip) => grip switch
    {
        SheetGrip.TopLeft or SheetGrip.Left or SheetGrip.BottomLeft => -1,
        SheetGrip.TopRight or SheetGrip.Right or SheetGrip.BottomRight => 1,
        _ => 0,
    };

    /// <summary>Gets which level side a grip moves.</summary>
    /// <param name="grip">The grip.</param>
    /// <returns>-1 for the top, 1 for the bottom, or 0 for neither.</returns>
    private static int Down(SheetGrip grip) => grip switch
    {
        SheetGrip.TopLeft or SheetGrip.Top or SheetGrip.TopRight => -1,
        SheetGrip.BottomLeft or SheetGrip.Bottom or SheetGrip.BottomRight => 1,
        _ => 0,
    };

    /// <summary>Gets a side's length after its start or its end is dragged.</summary>
    /// <param name="start">Where it starts.</param>
    /// <param name="end">Where it ends.</param>
    /// <param name="at">Where the pointer is.</param>
    /// <param name="least">The least length.</param>
    /// <param name="dragged">Which end is dragged: -1 for the start, 1 for the end, or 0 for neither.</param>
    /// <returns>The length.</returns>
    private static double Length(double start, double end, double at, double least, int dragged) => dragged switch
    {
        < 0 => Math.Max(least, end - at),
        0 => end - start,
        _ => Math.Max(least, at - start),
    };

    /// <summary>Gets which grip along a side a place is on.</summary>
    /// <param name="at">The place.</param>
    /// <param name="start">Where the side starts.</param>
    /// <param name="end">Where it ends.</param>
    /// <param name="reach">How far from a grip still counts.</param>
    /// <returns>-1 for the start, 0 for the middle, 1 for the end, or 2 for none.</returns>
    private static int Place(double at, double start, double end, double reach)
    {
        if (Math.Abs(at - start) <= reach)
        {
            return -1;
        }

        if (Math.Abs(at - end) <= reach)
        {
            return 1;
        }

        return Math.Abs(at - ((start + end) * Half)) <= reach ? 0 : 1 + 1;
    }
}
