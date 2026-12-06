// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>The tiles of one sheet at one scale.</summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="ScaleKey">The quantised scale.</param>
/// <param name="Scale">Device pixels per sheet unit.</param>
/// <param name="PixelWidth">The sheet's width at the scale.</param>
/// <param name="PixelHeight">The sheet's height at the scale.</param>
/// <param name="OriginX">The sheet's left in the layout.</param>
/// <param name="OriginY">The sheet's top in the layout.</param>
[DebuggerDisplay("SheetGrid: {Sheet} at {Scale}")]
public readonly record struct SheetGrid(int Sheet, int ScaleKey, float Scale, int PixelWidth, int PixelHeight, double OriginX, double OriginY);
