// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text;

/// <summary>Receives a glyph outline in font units and adds it to a path in pixels.</summary>
/// <param name="path">The path the outline is added to.</param>
/// <param name="scale">The pixels of one font unit.</param>
/// <param name="originX">The x of the glyph origin in pixels.</param>
/// <param name="baseline">The y of the baseline in pixels, growing downwards.</param>
internal readonly ref struct OutlinePen(ImagePath path, float scale, float originX, float baseline) : IGlyphOutlineSink
{
    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void MoveTo(float x, float y) => path.MoveTo(ToPixel(x, y));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void LineTo(float x, float y) => path.LineTo(ToPixel(x, y));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void QuadraticTo(float controlX, float controlY, float x, float y) => path.QuadraticTo(ToPixel(controlX, controlY), ToPixel(x, y));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void CubicTo(float control1X, float control1Y, float control2X, float control2Y, float x, float y) =>
        path.CubicTo(ToPixel(control1X, control1Y), ToPixel(control2X, control2Y), ToPixel(x, y));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Close() => path.Close();

    /// <summary>Turns a point in font units, whose y grows upwards, into a pixel point whose y grows downwards.</summary>
    /// <param name="x">The x in font units.</param>
    /// <param name="y">The y in font units.</param>
    /// <returns>The pixel point.</returns>
    /// <remarks>
    /// The path is built in pixels, not moved by a transform afterwards, because it flattens curves to a tolerance in its own units.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Vector2 ToPixel(float x, float y) => new(originX + (x * scale), baseline - (y * scale));
}
