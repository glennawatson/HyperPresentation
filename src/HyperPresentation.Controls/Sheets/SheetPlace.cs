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
    /// <summary>Gets the window point of a point on the sheet.</summary>
    /// <param name="x">The point's x, in sheet units.</param>
    /// <param name="y">The point's y, in sheet units.</param>
    /// <returns>The point in the window, as an empty box.</returns>
    public LayoutRect ToWindow(double x, double y) => new(Bounds.X + (x * Scale), Bounds.Y + (y * Scale), 0, 0);
}
