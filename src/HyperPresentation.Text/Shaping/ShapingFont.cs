// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Shaping;

/// <summary>What the shaper reads of a face: its glyph for a character, its advances, and its layout tables.</summary>
/// <param name="program">The face's font program.</param>
[DebuggerDisplay("ShapingFont: {UnitsPerEm} units per em")]
internal sealed class ShapingFont(TrueTypeProgram program)
{
    /// <summary>Gets the units of one em.</summary>
    internal int UnitsPerEm => (int)program.UnitsPerEm;

    /// <summary>Gets how far a glyph moves the pen down in vertical text, in font units: an em for every glyph, as interface text runs across.</summary>
    internal int DesignVerticalAdvance => UnitsPerEm;

    /// <summary>Gets the glyph of a character.</summary>
    /// <param name="codePoint">The character.</param>
    /// <returns>The glyph, or 0 when the face has none.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal int GetGlyph(int codePoint) => Math.Max(program.GetGlyphByUnicode(codePoint), 0);

    /// <summary>Gets how far a glyph moves the pen across, in font units.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The advance.</returns>
    internal int GetDesignAdvance(int glyph) => (int)program.GetAdvanceWidth(glyph);

    /// <summary>Gets the bytes of a table.</summary>
    /// <param name="tag">The table tag.</param>
    /// <returns>The table, or empty.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal ReadOnlyMemory<byte> TableMemory(uint tag) => program.Table(tag);
}
