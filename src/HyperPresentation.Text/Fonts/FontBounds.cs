// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text.Fonts;

/// <summary>A box in font units, y up, as a font's head or CFF table gives it.</summary>
/// <param name="Left">The least x.</param>
/// <param name="Bottom">The least y.</param>
/// <param name="Right">The greatest x.</param>
/// <param name="Top">The greatest y.</param>
[DebuggerDisplay("FontBounds: {Left},{Bottom} to {Right},{Top}")]
internal readonly record struct FontBounds(float Left, float Bottom, float Right, float Top)
{
    /// <summary>Makes a box from two corners in any order.</summary>
    /// <param name="x1">One corner's x.</param>
    /// <param name="y1">One corner's y.</param>
    /// <param name="x2">The other corner's x.</param>
    /// <param name="y2">The other corner's y.</param>
    /// <returns>The box.</returns>
    internal static FontBounds FromCorners(float x1, float y1, float x2, float y2) =>
        new(Math.Min(x1, x2), Math.Min(y1, y2), Math.Max(x1, x2), Math.Max(y1, y2));
}
