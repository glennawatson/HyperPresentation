// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Shapes;

/// <summary>A box snapped to whole device pixels.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
[DebuggerDisplay("PixelBox: {X},{Y} {Width} x {Height}")]
internal readonly record struct PixelBox(int X, int Y, int Width, int Height)
{
    /// <summary>Gets a value indicating whether the box has no area.</summary>
    internal bool IsEmpty => Width <= 0 || Height <= 0;

    /// <summary>Snaps a box to whole pixels, rounding each edge.</summary>
    /// <param name="bounds">The box.</param>
    /// <returns>The snapped box.</returns>
    internal static PixelBox Of(in LayoutRect bounds)
    {
        var left = (int)Math.Round(bounds.X);
        var top = (int)Math.Round(bounds.Y);
        return new(left, top, (int)Math.Round(bounds.Right) - left, (int)Math.Round(bounds.Bottom) - top);
    }
}
