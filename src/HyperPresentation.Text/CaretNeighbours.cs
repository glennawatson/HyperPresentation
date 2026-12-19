// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace HyperPresentation.Text;

/// <summary>Finds which character a place in the text goes with.</summary>
internal static class CaretNeighbours
{
    /// <summary>Tells whether a character belongs with the one before it: a space, a joining mark or an invisible control.</summary>
    /// <param name="rune">The character.</param>
    /// <returns><see langword="true"/> when it takes the font of the text around it.</returns>
    internal static bool FollowsNeighbour(Rune rune) => Rune.GetUnicodeCategory(rune) is
        UnicodeCategory.SpaceSeparator or UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark
        or UnicodeCategory.Format or UnicodeCategory.Control;
}
