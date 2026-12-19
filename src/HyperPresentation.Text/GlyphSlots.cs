// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text;

/// <summary>Makes the places a face's glyphs are kept in.</summary>
internal static class GlyphSlots
{
    /// <summary>Makes the kept glyph slots, none looked up yet.</summary>
    /// <returns>The slots.</returns>
    internal static int[] CreateGlyphSlots()
    {
        var slots = new int[FontFace.KeptCharacters];
        Array.Fill(slots, FontFace.Unknown);
        return slots;
    }
}
