// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;

namespace HyperPresentation.Text;

/// <summary>The outlines of a run's glyphs, in pixels, and the colour they are written in.</summary>
/// <param name="Outlines">The glyph outlines.</param>
/// <param name="Color">The colour as 0xAARRGGBB.</param>
[DebuggerDisplay("GlyphInk {Outlines.SegmentCount} segments, {Color}")]
internal readonly record struct GlyphInk(ImagePath Outlines, uint Color);
