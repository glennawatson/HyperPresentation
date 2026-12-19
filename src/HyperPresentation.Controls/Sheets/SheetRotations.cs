// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Turns points, areas and pictures between a sheet the way up its source has it and the way a view shows it.</summary>
internal static class SheetRotations
{
    /// <summary>Gets whether a rotation swaps a sheet's width and height.</summary>
    /// <param name="rotation">The rotation.</param>
    /// <returns><see langword="true"/> for a quarter turn either way.</returns>
    internal static bool IsSideways(SheetRotation rotation) => rotation is SheetRotation.Clockwise or SheetRotation.CounterClockwise;

    /// <summary>Gets a size as it is after a rotation.</summary>
    /// <param name="size">The size.</param>
    /// <param name="rotation">The rotation.</param>
    /// <returns>The size shown.</returns>
    internal static SheetSize Turned(SheetSize size, SheetRotation rotation) => IsSideways(rotation) ? new(size.Height, size.Width) : size;

    /// <summary>Gets an area of a sheet in the window. Its width or height is below zero where the rotation runs it backwards, so a line keeps its ends.</summary>
    /// <param name="place">Where the sheet is.</param>
    /// <param name="area">The area, in sheet units.</param>
    /// <returns>The area in the window.</returns>
    internal static LayoutRect Directed(in SheetPlace place, in LayoutRect area)
    {
        var sheet = place.Bounds;
        var x = area.X * place.Scale;
        var y = area.Y * place.Scale;
        var width = area.Width * place.Scale;
        var height = area.Height * place.Scale;
        return place.Rotation switch
        {
            SheetRotation.Clockwise => new(sheet.Right - y, sheet.Y + x, -height, width),
            SheetRotation.UpsideDown => new(sheet.Right - x, sheet.Bottom - y, -width, -height),
            SheetRotation.CounterClockwise => new(sheet.X + y, sheet.Bottom - x, height, -width),
            _ => new(sheet.X + x, sheet.Y + y, width, height),
        };
    }

    /// <summary>Gets an area of a sheet in the window, from its top left corner there.</summary>
    /// <param name="place">Where the sheet is.</param>
    /// <param name="area">The area, in sheet units.</param>
    /// <returns>The area in the window.</returns>
    internal static LayoutRect Upright(in SheetPlace place, in LayoutRect area)
    {
        var turned = Directed(place, area);
        return place.Rotation == SheetRotation.None
            ? turned
            : new(Math.Min(turned.X, turned.Right), Math.Min(turned.Y, turned.Bottom), Math.Abs(turned.Width), Math.Abs(turned.Height));
    }

    /// <summary>Gets the point of a sheet at a window point.</summary>
    /// <param name="place">Where the sheet is.</param>
    /// <param name="x">The window point's x.</param>
    /// <param name="y">The window point's y.</param>
    /// <returns>The point, in sheet units, which is past the sheet's edges when the window point is.</returns>
    internal static SheetPoint PointAt(in SheetPlace place, double x, double y)
    {
        var sheet = place.Bounds;
        var scale = place.Scale;
        return place.Rotation switch
        {
            SheetRotation.Clockwise => new(place.Sheet, (y - sheet.Y) / scale, (sheet.Right - x) / scale),
            SheetRotation.UpsideDown => new(place.Sheet, (sheet.Right - x) / scale, (sheet.Bottom - y) / scale),
            SheetRotation.CounterClockwise => new(place.Sheet, (sheet.Bottom - y) / scale, (x - sheet.X) / scale),
            _ => new(place.Sheet, (x - sheet.X) / scale, (y - sheet.Y) / scale),
        };
    }

    /// <summary>Gets the line along what was the foot of an area before it was turned, as an underline of turned text runs.</summary>
    /// <param name="area">The area in the window.</param>
    /// <param name="line">The line's thickness.</param>
    /// <param name="rotation">How the sheet is turned.</param>
    /// <returns>The line.</returns>
    internal static LayoutRect FootOf(in LayoutRect area, double line, SheetRotation rotation) => rotation switch
    {
        SheetRotation.Clockwise => new(Math.Round(area.X), area.Y, line, area.Height),
        SheetRotation.UpsideDown => new(area.X, Math.Round(area.Y), area.Width, line),
        SheetRotation.CounterClockwise => new(Math.Round(area.Right - line), area.Y, line, area.Height),
        _ => new(area.X, Math.Round(area.Bottom - line), area.Width, line),
    };

    /// <summary>Writes a picture's pixels into a surface, turned.</summary>
    /// <param name="target">The surface's pixels, as wide as the turned picture.</param>
    /// <param name="picture">The picture, and how it is turned.</param>
    /// <returns><see langword="true"/> once written.</returns>
    internal static bool CopyTurned(RenderTarget target, in TurnedPicture picture)
    {
        var image = picture.Image;
        var source = MemoryMarshal.Cast<byte, uint>(image.Bgra.Span);
        for (var row = 0; row < target.Height; row++)
        {
            var line = MemoryMarshal.Cast<byte, uint>(target.Pixels.Slice(row * target.Stride, target.Width * sizeof(uint)));
            for (var column = 0; column < line.Length; column++)
            {
                var at = picture.Rotation switch
                {
                    SheetRotation.Clockwise => ((image.Height - 1 - column) * image.Width) + row,
                    SheetRotation.UpsideDown => ((image.Height - 1 - row) * image.Width) + image.Width - 1 - column,
                    _ => (column * image.Width) + image.Width - 1 - row,
                };
                line[column] = source[at];
            }
        }

        return true;
    }
}
