// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>Where a sheet is on screen in a frame.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="Bounds">The sheet's box in the window, in device pixels.</param>
/// <param name="Scale">Device pixels per sheet unit.</param>
[DebuggerDisplay("SheetPlace: {Sheet} at {Bounds}")]
public readonly record struct SheetPlace(int Sheet, LayoutRect Bounds, float Scale)
{
    /// <summary>Gets how the view turns the sheet. <see cref="Bounds"/> is the sheet as it is shown, so a quarter turn swaps its width and height.</summary>
    public SheetRotation Rotation { get; init; }

    /// <summary>Gets the window point of a point on the sheet.</summary>
    /// <param name="x">The point's x, in sheet units.</param>
    /// <param name="y">The point's y, in sheet units.</param>
    /// <returns>The point in the window, as an empty box.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public LayoutRect ToWindow(double x, double y) => SheetRotations.Upright(this, new(x, y, 0, 0));

    /// <summary>Gets the window box of an area of the sheet.</summary>
    /// <param name="area">The area, in sheet units.</param>
    /// <returns>The box in the window.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public LayoutRect ToWindow(in LayoutRect area) => SheetRotations.Upright(this, area);

    /// <summary>Gets the point of the sheet at a window point.</summary>
    /// <param name="x">The window point's x.</param>
    /// <param name="y">The window point's y.</param>
    /// <returns>The point, in sheet units, which is past the sheet's edges when the window point is.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public SheetPoint ToSheet(double x, double y) => SheetRotations.PointAt(this, x, y);
}
