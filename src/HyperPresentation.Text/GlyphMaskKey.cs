// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What makes one filled glyph the same as another: the face, the glyph, its size, and the part of a pixel its pen sits at.</summary>
/// <param name="Face">The face, compared as the one object it is.</param>
/// <param name="Glyph">The glyph's number in the face.</param>
/// <param name="Size">The size in pixels.</param>
/// <param name="Step">The pen's place inside its pixel: the horizontal step, and the vertical step times the steps in a pixel.</param>
[DebuggerDisplay("GlyphMaskKey: glyph {Glyph} at {Size} px, step {Step}")]
public readonly record struct GlyphMaskKey(FontFace Face, int Glyph, float Size, int Step);
