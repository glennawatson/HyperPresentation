// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What makes one glyph's outline the same as another: the face, the glyph and its size.</summary>
/// <param name="Face">The face, compared as the one object it is.</param>
/// <param name="Glyph">The glyph's number in the face.</param>
/// <param name="Size">The size in pixels.</param>
[DebuggerDisplay("GlyphOutlineKey: glyph {Glyph} at {Size} px")]
public readonly record struct GlyphOutlineKey(FontFace Face, int Glyph, float Size);
