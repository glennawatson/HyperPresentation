// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>Tests for <see cref="SheetGrips"/>.</summary>
public sealed class SheetGripsTests
{
    /// <summary>The area's left and top.</summary>
    private const double Start = 100;

    /// <summary>The area's width.</summary>
    private const double Width = 80;

    /// <summary>The area's height.</summary>
    private const double Height = 40;

    /// <summary>How far from a grip still counts.</summary>
    private const double Reach = 3;

    /// <summary>How far a grip is dragged.</summary>
    private const double Dragged = 10;

    /// <summary>The least side.</summary>
    private const double Least = 2;

    /// <summary>The area.</summary>
    private static readonly LayoutRect Area = new(Start, Start, Width, Height);

    /// <summary>Verifies that each grip is found near its place on the edge.</summary>
    /// <param name="across">Where along the width: 0, 0.5 or 1.</param>
    /// <param name="down">Where along the height.</param>
    /// <param name="grip">The grip there.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, SheetGrip.TopLeft)]
    [Arguments(0.5, 0, SheetGrip.Top)]
    [Arguments(1, 0, SheetGrip.TopRight)]
    [Arguments(1, 0.5, SheetGrip.Right)]
    [Arguments(1, 1, SheetGrip.BottomRight)]
    [Arguments(0.5, 1, SheetGrip.Bottom)]
    [Arguments(0, 1, SheetGrip.BottomLeft)]
    [Arguments(0, 0.5, SheetGrip.Left)]
    [Arguments(0.5, 0.5, SheetGrip.None)]
    [Arguments(0.25, 0, SheetGrip.None)]
    [Arguments(0, 0.25, SheetGrip.None)]
    [Arguments(0.25, 1, SheetGrip.None)]
    public async Task At_FindsTheGripInReach(double across, double down, SheetGrip grip) =>
        await Assert.That(SheetGrips.At(Area, Start + (Width * across) + Reach, Start + (Height * down) - Reach, Reach)).IsEqualTo(grip);

    /// <summary>Verifies that a grip moves its own sides and leaves the ones across from it.</summary>
    /// <param name="grip">The grip.</param>
    /// <param name="left">How far the left side moves.</param>
    /// <param name="top">How far the top moves.</param>
    /// <param name="right">How far the right side moves.</param>
    /// <param name="bottom">How far the bottom moves.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SheetGrip.TopLeft, 1, 1, 0, 0)]
    [Arguments(SheetGrip.Top, 0, 1, 0, 0)]
    [Arguments(SheetGrip.TopRight, 0, 1, 1, 0)]
    [Arguments(SheetGrip.Right, 0, 0, 1, 0)]
    [Arguments(SheetGrip.BottomRight, 0, 0, 1, 1)]
    [Arguments(SheetGrip.Bottom, 0, 0, 0, 1)]
    [Arguments(SheetGrip.BottomLeft, 1, 0, 0, 1)]
    [Arguments(SheetGrip.Left, 1, 0, 0, 0)]
    [Arguments(SheetGrip.None, 0, 0, 0, 0)]
    public async Task Drag_MovesTheGripsSides(SheetGrip grip, int left, int top, int right, int bottom)
    {
        var x = (left > 0 ? Area.X : Area.Right) + Dragged;
        var y = (top > 0 ? Area.Y : Area.Bottom) + Dragged;

        var area = SheetGrips.Drag(Area, grip, x, y, Least, false);

        using (Assert.Multiple())
        {
            await Assert.That(area.X).IsEqualTo(Area.X + (left * Dragged));
            await Assert.That(area.Y).IsEqualTo(Area.Y + (top * Dragged));
            await Assert.That(area.Right).IsEqualTo(Area.Right + (right * Dragged));
            await Assert.That(area.Bottom).IsEqualTo(Area.Bottom + (bottom * Dragged));
        }
    }

    /// <summary>Verifies that an area is never turned inside out, and that a corner keeps its shape when asked, which a side does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Drag_KeepsTheLeastSizeAndTheShape()
    {
        var inside = SheetGrips.Drag(Area, SheetGrip.TopLeft, Area.Right + Dragged, Area.Bottom + Dragged, Least, false);
        var shaped = SheetGrips.Drag(Area, SheetGrip.TopLeft, Area.X - Width, Area.Y, Least, true);
        var side = SheetGrips.Drag(Area, SheetGrip.Right, Area.Right + Width, Area.Y, Least, true);
        var flat = SheetGrips.Drag(Area with { Height = 0 }, SheetGrip.BottomRight, Area.Right, Area.Bottom, Least, true);

        using (Assert.Multiple())
        {
            await Assert.That(inside).IsEqualTo(new(Area.Right - Least, Area.Bottom - Least, Least, Least));
            await Assert.That(shaped).IsEqualTo(new(Area.X - Width, Area.Y - Height, Width + Width, Height + Height));
            await Assert.That(side).IsEqualTo(Area with { Width = Width + Width });
            await Assert.That(flat).IsEqualTo(Area);
        }
    }
}
