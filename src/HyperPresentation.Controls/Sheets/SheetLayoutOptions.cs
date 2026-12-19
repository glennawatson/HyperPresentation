// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a sheet layout is made from, besides the sheets.</summary>
/// <param name="Arrangement">How the sheets are set out.</param>
/// <param name="Scale">Device pixels per sheet unit.</param>
/// <param name="Spacing">The gap between sheets, in device pixels.</param>
/// <param name="Margin">The space around the sheets, in device pixels.</param>
/// <param name="ViewportWidth">The view's width, which narrower sheets are centred in.</param>
[DebuggerDisplay("SheetLayoutOptions: {Arrangement} x{Scale}")]
public readonly record struct SheetLayoutOptions(SheetArrangement Arrangement, float Scale, double Spacing, double Margin, double ViewportWidth)
{
    /// <summary>Gets a value indicating whether each row runs from right to left, as books in Arabic, Hebrew and Japanese do.</summary>
    public bool IsRightToLeft { get; init; }

    /// <summary>Gets a value indicating whether one row shows at a time, each in a slot at least as tall as the view, as slides do.</summary>
    public bool IsPaged { get; init; }

    /// <summary>Gets how the sheets are turned.</summary>
    public SheetRotation Rotation { get; init; }

    /// <summary>Gets the view's height, which a row shown alone is centred down; zero when every row shows.</summary>
    public double ViewportHeight { get; init; }
}
