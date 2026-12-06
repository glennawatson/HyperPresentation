// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Shapes;

/// <summary>What one cached glyph looks like.</summary>
/// <param name="Kind">The drawing.</param>
/// <param name="Size">The side of the square tile in device pixels.</param>
/// <param name="Stroke">The line thickness in device pixels.</param>
/// <param name="Color">The colour as 0xAARRGGBB.</param>
[DebuggerDisplay("GlyphKey: {Kind} {Size} px")]
public readonly record struct GlyphKey(GlyphKind Kind, int Size, int Stroke, uint Color);
