// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>A kept glyph and where its coverage goes on a label's surface.</summary>
/// <param name="X">The column of the coverage's left edge.</param>
/// <param name="Y">The row of the coverage's top edge.</param>
/// <param name="Mask">The glyph.</param>
[DebuggerDisplay("MaskPlace: {X}, {Y}")]
public readonly record struct MaskPlace(int X, int Y, GlyphMask Mask);
