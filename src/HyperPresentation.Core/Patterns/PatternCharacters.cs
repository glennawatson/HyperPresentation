// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;

namespace HyperPresentation.Core.Patterns;

/// <summary>Says which characters the parts of a pattern take, as the framework's regular expressions do.</summary>
public static class PatternCharacters
{
    /// <summary>The line feed, which <c>.</c> does not take.</summary>
    private const char LineFeed = '\n';

    /// <summary>The zero width non joiner, part of a word for <c>\b</c>.</summary>
    private const char NonJoiner = '‌';

    /// <summary>The zero width joiner, part of a word for <c>\b</c>.</summary>
    private const char Joiner = '‍';

    /// <summary>Gets the categories of <c>\d</c>.</summary>
    public static int Digits => Bit(UnicodeCategory.DecimalDigitNumber);

    /// <summary>Gets the categories of <c>\w</c>.</summary>
    public static int Words => Letters | Bit(UnicodeCategory.NonSpacingMark) | Digits | Bit(UnicodeCategory.ConnectorPunctuation);

    /// <summary>Gets the categories of <c>\p{L}</c>.</summary>
    public static int Letters =>
        Bit(UnicodeCategory.LowercaseLetter)
        | Bit(UnicodeCategory.UppercaseLetter)
        | Bit(UnicodeCategory.TitlecaseLetter)
        | Bit(UnicodeCategory.OtherLetter)
        | Bit(UnicodeCategory.ModifierLetter);

    /// <summary>Gets the bit of one category.</summary>
    /// <param name="category">The category.</param>
    /// <returns>The bit.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Bit(UnicodeCategory category) => 1 << (int)category;

    /// <summary>Gets whether an instruction takes a character.</summary>
    /// <param name="step">The instruction.</param>
    /// <param name="sets">The pattern's sets.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it does; <see langword="false"/> for one that takes none.</returns>
    public static bool Takes(in PatternStep step, PatternSet[] sets, char character) => step.Op switch
    {
        PatternOp.Character => step.Value == character,
        PatternOp.Set => Contains(sets[step.Value], character),
        PatternOp.Any => character != LineFeed,
        _ => false,
    };

    /// <summary>Gets whether a set holds a character.</summary>
    /// <param name="set">The set.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool Contains(PatternSet set, char character) => (InRanges(set.Ranges, character) || InCategories(set.Categories, character)) != set.Negated;

    /// <summary>Gets whether a character is part of a word, as <c>\b</c> sees it.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public static bool IsWord(char character) => (Words & Bit(char.GetUnicodeCategory(character))) != 0 || character is NonJoiner or Joiner;

    /// <summary>Gets whether a run holds a character.</summary>
    /// <param name="ranges">The runs.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    private static bool InRanges(PatternRange[] ranges, char character)
    {
        foreach (var (first, last) in ranges)
        {
            if (character >= first && character <= last)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a class holds a character.</summary>
    /// <param name="categories">The classes.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when one does.</returns>
    private static bool InCategories(PatternCategory[] categories, char character)
    {
        foreach (var (mask, negated) in categories)
        {
            var inside = mask == 0 ? char.IsWhiteSpace(character) : (mask & Bit(char.GetUnicodeCategory(character))) != 0;
            if (inside != negated)
            {
                return true;
            }
        }

        return false;
    }
}
