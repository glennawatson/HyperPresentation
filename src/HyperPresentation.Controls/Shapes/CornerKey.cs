// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Shapes;

/// <summary>What one cached corner of a rounded box looks like.</summary>
/// <param name="Radius">The radius in device pixels, which is also the side of the tile.</param>
/// <param name="Line">The outline thickness in device pixels, or 0 for none.</param>
/// <param name="Fill">The inside colour as 0xAARRGGBB.</param>
/// <param name="Border">The outline colour as 0xAARRGGBB.</param>
/// <param name="Corner">Which corner.</param>
[DebuggerDisplay("CornerKey: {Corner} r{Radius} line {Line}")]
public readonly record struct CornerKey(int Radius, int Line, uint Fill, uint Border, Corner Corner);
