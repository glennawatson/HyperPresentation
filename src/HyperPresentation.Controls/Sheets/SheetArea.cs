// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>An area of one sheet, in sheet units from the sheet's top left corner, down and across.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
[DebuggerDisplay("SheetArea: {Sheet} at ({X}, {Y}) {Width}x{Height}")]
public readonly record struct SheetArea(int Sheet, double X, double Y, double Width, double Height)
{
    /// <summary>Gets a value indicating whether the area is on a sheet and has room in both directions.</summary>
    public bool IsUsable => Sheet >= 0 && Width > 0 && Height > 0 && double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Width) && double.IsFinite(Height);

    /// <summary>Gets the area between two points on one sheet, whichever way round they are, or an empty area when they are on different sheets.</summary>
    /// <param name="start">One corner.</param>
    /// <param name="end">The opposite corner.</param>
    /// <returns>The area.</returns>
    public static SheetArea Between(SheetPoint start, SheetPoint end)
    {
        if (!start.IsOnSheet || start.Sheet != end.Sheet)
        {
            return new(-1, 0, 0, 0, 0);
        }

        var left = Math.Min(start.X, end.X);
        var top = Math.Min(start.Y, end.Y);
        return new(start.Sheet, left, top, Math.Max(start.X, end.X) - left, Math.Max(start.Y, end.Y) - top);
    }
}
