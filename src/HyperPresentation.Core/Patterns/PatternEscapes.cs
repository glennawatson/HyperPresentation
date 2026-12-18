// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Generic;
using System.Globalization;

namespace HyperPresentation.Core.Patterns;

/// <summary>Reads what follows a backslash.</summary>
internal static class PatternEscapes
{
    /// <summary>The hexadecimal digits of <c>\x</c>.</summary>
    private const int ShortDigits = 2;

    /// <summary>The hexadecimal digits of <c>\u</c>.</summary>
    private const int LongDigits = 4;

    /// <summary>The base of those digits.</summary>
    private const int Sixteen = 16;

    /// <summary>The bell, <c>\a</c>.</summary>
    private const char Bell = '\a';

    /// <summary>The escape, <c>\e</c>.</summary>
    private const char Escape = '\u001B';

    /// <summary>Reads an escape outside a set.</summary>
    /// <param name="reading">The reading, on the character after the backslash.</param>
    internal static void Read(PatternReading reading)
    {
        if (TryAnchor(reading.Peek(), out var anchor))
        {
            reading.Position++;
            PatternAssembly.Anchor(reading, anchor);
            return;
        }

        if (TryCategory(reading, out var category))
        {
            reading.Sets.Add(new(false, [], [category]));
            PatternAssembly.Atom(reading, new(PatternOp.Set, reading.Sets.Count - 1, 0, 0));
            return;
        }

        var character = Character(reading);
        PatternAssembly.Atom(reading, new(PatternOp.Character, character, 0, 0));
    }

    /// <summary>Reads an escape that is a class of characters.</summary>
    /// <param name="reading">The reading, on the character after the backslash.</param>
    /// <param name="category">The class.</param>
    /// <returns><see langword="true"/> when it was one, or was meant to be and is not supported.</returns>
    internal static bool TryCategory(PatternReading reading, out PatternCategory category)
    {
        var letter = reading.Peek();
        var negated = char.IsUpper(letter);
        var mask = char.ToLowerInvariant(letter) switch
        {
            'd' => PatternCharacters.Digits,
            'w' => PatternCharacters.Words,
            's' => 0,
            'p' => -1,
            _ => int.MinValue,
        };
        if (mask == int.MinValue)
        {
            category = default;
            return false;
        }

        reading.Position++;
        category = new(mask < 0 ? Property(reading) : mask, negated);
        return true;
    }

    /// <summary>Reads an escape that stands for one character.</summary>
    /// <param name="reading">The reading, on the character after the backslash.</param>
    /// <returns>The character.</returns>
    internal static char Character(PatternReading reading)
    {
        if (reading.Position >= reading.Text.Length)
        {
            reading.Fail("ends with a backslash");
            return '\0';
        }

        var letter = reading.Take();
        return letter switch
        {
            'a' => Bell,
            'e' => Escape,
            'f' => '\f',
            'n' => '\n',
            'r' => '\r',
            't' => '\t',
            'v' => '\v',
            'x' => Code(reading, ShortDigits),
            'u' => Code(reading, LongDigits),
            _ => Punctuation(reading, letter),
        };
    }

    /// <summary>Gets the anchor a letter stands for.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="anchor">The anchor.</param>
    /// <returns><see langword="true"/> when it stands for one.</returns>
    private static bool TryAnchor(char letter, out PatternAnchor anchor)
    {
        anchor = letter switch
        {
            'A' => PatternAnchor.Start,
            'Z' => PatternAnchor.End,
            'z' => PatternAnchor.VeryEnd,
            'b' => PatternAnchor.Boundary,
            _ => PatternAnchor.NotBoundary,
        };
        return letter is 'A' or 'Z' or 'z' or 'b' or 'B';
    }

    /// <summary>Gets a character that stands for itself once escaped: any that is not part of a word.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="letter">The character.</param>
    /// <returns>The same character, after failing the reading for a letter or digit.</returns>
    private static char Punctuation(PatternReading reading, char letter)
    {
        if (PatternCharacters.IsWord(letter))
        {
            reading.Fail($"uses \\{letter}, which is not supported");
        }

        return letter;
    }

    /// <summary>Reads the character a number of hexadecimal digits names.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="digits">The number of digits.</param>
    /// <returns>The character.</returns>
    private static char Code(PatternReading reading, int digits)
    {
        var code = 0;
        for (var i = 0; i < digits; i++)
        {
            var digit = reading.Take();
            if (!System.Uri.IsHexDigit(digit))
            {
                reading.Fail("has a character code with too few hexadecimal digits");
                return '\0';
            }

            code = (code * Sixteen) + System.Uri.FromHex(digit);
        }

        return (char)code;
    }

    /// <summary>Reads the general category a <c>\p</c> names in braces.</summary>
    /// <param name="reading">The reading, after the <c>p</c>.</param>
    /// <returns>The mask of the categories, or 0 when the name is not supported.</returns>
    private static int Property(PatternReading reading)
    {
        var close = reading.TryTake('{') ? reading.Text.IndexOf('}', reading.Position) : -1;
        var name = close < 0 ? string.Empty : reading.Text.Substring(reading.Position, close - reading.Position);
        var mask = 0;
        foreach (var pair in Categories())
        {
            var whole = pair.Key.Length == name.Length && pair.Key == name;
            var group = name.Length == 1 && pair.Key[0] == name[0];
            mask |= whole || group ? PatternCharacters.Bit(pair.Value) : 0;
        }

        if (mask == 0)
        {
            reading.Fail($"uses \\p{{{name}}}, which is not a supported Unicode category");
            return 0;
        }

        reading.Position = close + 1;
        return mask;
    }

    /// <summary>Gets the two letter names of the Unicode general categories.</summary>
    /// <returns>Each name and its category.</returns>
    private static IEnumerable<KeyValuePair<string, UnicodeCategory>> Categories()
    {
        var names = "Lu Ll Lt Lm Lo Mn Mc Me Nd Nl No Zs Zl Zp Cc Cf Cs Co Pc Pd Ps Pe Pi Pf Po Sm Sc Sk So Cn".Split(' ');
        UnicodeCategory[] categories =
        [
            UnicodeCategory.UppercaseLetter, UnicodeCategory.LowercaseLetter, UnicodeCategory.TitlecaseLetter, UnicodeCategory.ModifierLetter,
            UnicodeCategory.OtherLetter, UnicodeCategory.NonSpacingMark, UnicodeCategory.SpacingCombiningMark, UnicodeCategory.EnclosingMark,
            UnicodeCategory.DecimalDigitNumber, UnicodeCategory.LetterNumber, UnicodeCategory.OtherNumber, UnicodeCategory.SpaceSeparator,
            UnicodeCategory.LineSeparator, UnicodeCategory.ParagraphSeparator, UnicodeCategory.Control, UnicodeCategory.Format,
            UnicodeCategory.Surrogate, UnicodeCategory.PrivateUse, UnicodeCategory.ConnectorPunctuation, UnicodeCategory.DashPunctuation,
            UnicodeCategory.OpenPunctuation, UnicodeCategory.ClosePunctuation, UnicodeCategory.InitialQuotePunctuation,
            UnicodeCategory.FinalQuotePunctuation, UnicodeCategory.OtherPunctuation, UnicodeCategory.MathSymbol, UnicodeCategory.CurrencySymbol,
            UnicodeCategory.ModifierSymbol, UnicodeCategory.OtherSymbol, UnicodeCategory.OtherNotAssigned,
        ];
        for (var i = 0; i < names.Length; i++)
        {
            yield return new(names[i], categories[i]);
        }
    }
}
