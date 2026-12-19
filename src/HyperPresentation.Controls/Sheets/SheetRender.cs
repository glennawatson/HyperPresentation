// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A part of a sheet to draw: the sheet, the scale, and where the pixels' top left corner falls on the scaled sheet.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="Scale">The pixels per sheet unit.</param>
/// <param name="OffsetX">The pixels left of the part on the scaled sheet.</param>
/// <param name="OffsetY">The pixels above the part on the scaled sheet.</param>
[DebuggerDisplay("SheetRender: sheet {Sheet} x{Scale} at {OffsetX},{OffsetY}")]
public readonly record struct SheetRender(int Sheet, float Scale, int OffsetX, int OffsetY)
{
    /// <summary>
    /// Gets how the view turns the sheet. The source draws the sheet turned this way, and the scaled sheet the offsets are measured on is
    /// the turned one.
    /// </summary>
    public SheetRotation Rotation { get; init; }
}
