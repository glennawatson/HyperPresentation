// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Shaping;

/// <summary>
/// The bits of a glyph's feature mask. A lookup applies to a glyph when the glyph has one of the bits of the features that use the
/// lookup. The bits the shapers join into other constants or switch on stay constant.
/// </summary>
public static class ShapeMasks
{
    /// <summary>The ra of an Indic syllable that may take the reph form (rphf).</summary>
    public static readonly uint Reph = 1 << 5;

    /// <summary>A consonant of an Indic syllable that comes before its base, which may take a half form (half).</summary>
    public static readonly uint PreBase = 1 << 6;

    /// <summary>Marks the pre-base form of a subscript consonant of a Khmer syllable (feature pref).</summary>
    public static readonly uint Pref = 1 << 7;

    /// <summary>Marks the glyphs that follow the pre-base subscript ro of a Khmer syllable (feature cfar).</summary>
    public static readonly uint Cfar = 1 << 11;

    /// <summary>Set on every glyph; the features that apply everywhere use it.</summary>
    public static readonly uint Global = 1;

    /// <summary>Isolated Arabic form (isol).</summary>
    public static readonly uint Isolated = 1 << 1;

    /// <summary>Terminal Arabic form (fina).</summary>
    public static readonly uint Final = 1 << 2;

    /// <summary>Medial Arabic form (medi).</summary>
    public static readonly uint Medial = 1 << 3;

    /// <summary>Initial Arabic form (init).</summary>
    public static readonly uint Initial = 1 << 4;

    /// <summary>Marks the glyphs of a Khmer syllable that take below-base forms (feature blwf).</summary>
    public static readonly uint Blwf = 1 << 8;

    /// <summary>Marks the glyphs of a Khmer syllable that take above-base forms (feature abvf).</summary>
    public static readonly uint Abvf = 1 << 9;

    /// <summary>Marks the glyphs of a Khmer syllable that take post-base forms (feature pstf).</summary>
    public static readonly uint Pstf = 1 << 10;
}
