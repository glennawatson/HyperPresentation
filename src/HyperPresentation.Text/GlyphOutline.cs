// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>One glyph's outline read once from its face, as straight edges with the pen at the origin, and the box that holds it.</summary>
/// <param name="Start">Where the edges start in the masks' store of numbers.</param>
/// <param name="Length">The numbers the edges take, four for each edge; 0 for a glyph with no ink such as a space.</param>
/// <param name="Left">The outline's left edge in pixels.</param>
/// <param name="Top">The outline's top edge, negative above the baseline.</param>
/// <param name="Right">The outline's right edge.</param>
/// <param name="Bottom">The outline's bottom edge.</param>
[DebuggerDisplay("GlyphOutline: {Length} numbers")]
public readonly record struct GlyphOutline(int Start, int Length, float Left, float Top, float Right, float Bottom);
