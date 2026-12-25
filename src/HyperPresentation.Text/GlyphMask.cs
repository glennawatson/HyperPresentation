// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>One glyph filled once: where its coverage sits against the pen, and where the coverage is kept.</summary>
/// <param name="Left">The pixels from the pen's whole pixel to the coverage's left edge.</param>
/// <param name="Top">The pixels from the baseline's whole pixel to the coverage's top edge, negative above the baseline.</param>
/// <param name="Width">The coverage's width in pixels, 0 for a glyph with no ink such as a space.</param>
/// <param name="Height">The coverage's height in pixels.</param>
/// <param name="Start">Where the coverage starts in the masks' store.</param>
[DebuggerDisplay("GlyphMask: {Width} x {Height} at {Left}, {Top}")]
public readonly record struct GlyphMask(int Left, int Top, int Width, int Height, int Start);
