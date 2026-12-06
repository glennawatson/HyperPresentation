// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Describes a CFF font for <see cref="CffFontBuilder"/>.</summary>
/// <param name="CharStrings">The glyph charstrings.</param>
/// <param name="GlobalSubrs">The global subroutines.</param>
/// <param name="Privates">One private dictionary, or one per font dictionary of a CID-keyed font.</param>
/// <param name="IsCid">Whether the font is CID-keyed.</param>
/// <param name="FdSelect">The raw font dictionary selection of a CID-keyed font; empty leaves the operator out.</param>
/// <param name="TopExtras">Extra operators appended to the top dictionary.</param>
/// <param name="FontDictExtras">Extra operators appended to each font dictionary of a CID-keyed font.</param>
internal sealed record CffFontSpec(
    byte[][] CharStrings,
    byte[][] GlobalSubrs,
    CffPrivateSpec[] Privates,
    bool IsCid,
    byte[] FdSelect,
    byte[] TopExtras,
    byte[] FontDictExtras)
{
    /// <summary>Gets a name-keyed font with no subroutines and zero widths.</summary>
    /// <param name="charStrings">The charstrings, as text programs.</param>
    /// <returns>The spec.</returns>
    internal static CffFontSpec Simple(params string[] charStrings) =>
        Simple(0, 0, charStrings);

    /// <summary>Gets a name-keyed font with no subroutines.</summary>
    /// <param name="defaultWidth">The default width.</param>
    /// <param name="nominalWidth">The nominal width.</param>
    /// <param name="charStrings">The charstrings, as text programs.</param>
    /// <returns>The spec.</returns>
    internal static CffFontSpec Simple(int defaultWidth, int nominalWidth, params string[] charStrings) =>
        new([.. charStrings.Select(CharstringEncoder.Parse)], [], [new(defaultWidth, nominalWidth, [])], false, [], [], []);

    /// <summary>Gets a name-keyed font with subroutines.</summary>
    /// <param name="charString">The one charstring, as a text program.</param>
    /// <param name="globalSubrs">The global subroutines, as text programs.</param>
    /// <param name="localSubrs">The local subroutines, as text programs.</param>
    /// <returns>The spec.</returns>
    internal static CffFontSpec WithSubrs(string charString, string[] globalSubrs, string[] localSubrs) =>
        new(
            [CharstringEncoder.Parse(charString)],
            [.. globalSubrs.Select(CharstringEncoder.Parse)],
            [new(0, 0, [.. localSubrs.Select(CharstringEncoder.Parse)])],
            false,
            [],
            [],
            []);
}
