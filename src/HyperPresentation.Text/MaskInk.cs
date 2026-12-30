// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Text;

/// <summary>What a label's surface is written from: its glyphs, each kept filled, and the colour of its ink.</summary>
/// <param name="Places">The label's glyphs and where each goes.</param>
/// <param name="Masks">The store that keeps the glyphs' coverage.</param>
/// <param name="Color">The ink, as ARGB that is not premultiplied.</param>
[DebuggerDisplay("MaskInk: {Places.Count} glyphs")]
public readonly record struct MaskInk(List<MaskPlace> Places, GlyphMasks Masks, uint Color);
