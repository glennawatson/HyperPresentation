// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>How far from their place, and how much larger or smaller, sheets are drawn while a turn moves them.</summary>
/// <param name="X">How far right, in device pixels.</param>
/// <param name="Y">How far down, in device pixels.</param>
/// <param name="Grown">How much larger than their size, where 0 leaves them alone and -0.5 halves them.</param>
/// <param name="MiddleX">The window x that stays still as they grow.</param>
/// <param name="MiddleY">The window y that stays still as they grow.</param>
[DebuggerDisplay("SheetShift: ({X}, {Y}) grown {Grown}")]
public readonly record struct SheetShift(double X, double Y, double Grown, double MiddleX, double MiddleY)
{
    /// <summary>Gets a value indicating whether sheets are drawn at another size, so their tiles are sampled smoothly.</summary>
    public bool IsScaled => Math.Abs(Grown) > double.Epsilon;

    /// <summary>Moves and grows a window box.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The box as drawn.</returns>
    public LayoutRect Apply(in LayoutRect box)
    {
        var size = 1 + Grown;
        return new(MiddleX + ((box.X - MiddleX) * size) + X, MiddleY + ((box.Y - MiddleY) * size) + Y, box.Width * size, box.Height * size);
    }
}
