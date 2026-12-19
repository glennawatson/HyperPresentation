// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Text;

/// <summary>Unpacks the bundled fonts and finds which covers a character.</summary>
internal static class BundledFontUnpacking
{
    /// <summary>The start of the resource names.</summary>
    private const string ResourcePrefix = "HyperPresentation.Text.ScriptFaces.";

    /// <summary>The end of the resource names.</summary>
    private const string ResourceSuffix = "-Regular.ttf.z";

    /// <summary>Tells whether a font has every character of a text that is not a space or a control.</summary>
    /// <param name="face">The font.</param>
    /// <param name="text">The text.</param>
    /// <returns>Whether it does.</returns>
    internal static bool Covers(FontFace face, string text)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            if (!Rune.IsWhiteSpace(rune) && !Rune.IsControl(rune) && face.GlyphOfCodePoint(rune.Value) <= 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads the font of a script from the assembly.</summary>
    /// <param name="family">The font's family name.</param>
    /// <returns>The font file, or <see langword="null"/> when the assembly has none for the script.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static byte[]? Unpack(string family) =>
        BundledFaces.Unpack($"{ResourcePrefix}{family.Replace(" ", string.Empty, StringComparison.Ordinal)}{ResourceSuffix}");
}
