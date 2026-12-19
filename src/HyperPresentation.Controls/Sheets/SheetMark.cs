// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>An area a sheet view draws over a sheet, in sheet units from the sheet's top left corner, down and across.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Kind">How it is drawn.</param>
[DebuggerDisplay("SheetMark: {Kind} on {Sheet} at ({X}, {Y}) {Width}x{Height}")]
public readonly record struct SheetMark(int Sheet, double X, double Y, double Width, double Height, SheetMarkKind Kind)
{
    /// <summary>Gets the colour as 0xAARRGGBB, or 0 for the theme's. A mark must not say something by its colour alone.</summary>
    public uint Color { get; init; }

    /// <summary>Gets the thickness of its lines at a display scale of one, or 0 for the theme's.</summary>
    public double Thickness { get; init; }

    /// <summary>Gets the text of a label or a text.</summary>
    public string? Text { get; init; }

    /// <summary>Gets the picture of a picture mark.</summary>
    public Elements.ImagePixels? Picture { get; init; }
}
