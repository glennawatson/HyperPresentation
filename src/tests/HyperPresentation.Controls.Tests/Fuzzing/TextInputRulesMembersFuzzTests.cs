// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the helpers that decide which characters a text field takes: the character sets, casing, counting by characters a person sees, room, and shaping.</summary>
public sealed class TextInputRulesMembersFuzzTests
{
    /// <summary>The highest code point.</summary>
    private const int HighestCodePoint = 0x10FFFF;

    /// <summary>The most fragments in a generated text.</summary>
    private const int MostFragments = 12;

    /// <summary>The first printable ASCII character.</summary>
    private const int FirstPrintable = ' ';

    /// <summary>The last printable ASCII character.</summary>
    private const int LastPrintable = '~';

    /// <summary>The spare room left in a destination, in case shaping needs a little more room than the source.</summary>
    private const int Slack = 2;

    /// <summary>The largest limit tried.</summary>
    private const int MostLength = 12;

    /// <summary>The fragments texts are built from: plain letters and digits, accents, joined and lone surrogate halves, line breaks and signs.</summary>
    private static readonly string[] Fragments =
        ["a", "Z", "5", "é", "é", "\r\n", "\n", "\r", "\U0001F600", "\ud800", " ", "-", ".", "ß", "F", "g"];

    /// <summary>Gets any code point that is a character, including those outside the first plane.</summary>
    private static Gen<Rune> Runes { get; } = Gen.Int[0, HighestCodePoint].Where(Rune.IsValid).Select(static value => new Rune(value));

    /// <summary>Gets a text built from the fragments.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Fragments).Array[0, MostFragments].Select(string.Concat);

    /// <summary>Gets a casing that is defined, or a number that stands for none.</summary>
    private static Gen<TextCasing> Casings { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Enum<TextCasing>()),
        (FuzzCounts.Rare, Gen.Int.Select(static number => (TextCasing)number)));

    /// <summary>Gets rules with a limit, a casing, a character set and sometimes a list of allowed characters.</summary>
    private static Gen<TextRules> Rules { get; } = Gen.Select(
        Gen.Int[0, MostLength],
        Casings,
        Gen.Enum<TextCharacterSet>(),
        Gen.OneOf(null, CharacterRanges.Parse("a-z"), CharacterRanges.Parse("0-9 A-F")),
        static (limit, casing, set, allowed) => new TextRules(limit, casing, set, allowed));

    /// <summary>Verifies that each character set takes exactly the characters it is named for, and that the sets nest as their names say.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Allows_AnyCharacter_FollowsTheNameOfTheSet()
    {
        var checkedCases = 0;
        Runes.Sample(
            rune =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var digit = rune.Value is >= '0' and <= '9';
                var printable = rune.Value is >= FirstPrintable and <= LastPrintable;
                var hex = digit || (rune.Value is >= 'a' and <= 'f') || (rune.Value is >= 'A' and <= 'F');
                var letter = Rune.IsLetter(rune);
                return TextInputRules.Allows(TextCharacterSet.Any, rune)
                    && TextInputRules.Allows(TextCharacterSet.Digits, rune) == digit
                    && TextInputRules.Allows(TextCharacterSet.Hexadecimal, rune) == hex
                    && TextInputRules.Allows(TextCharacterSet.PrintableAscii, rune) == printable
                    && (!letter || TextInputRules.Allows(TextCharacterSet.Letters, rune))
                    && (!TextInputRules.Allows(TextCharacterSet.Letters, rune) || TextInputRules.Allows(TextCharacterSet.LettersOrDigits, rune))
                    && (!Rune.IsDigit(rune) || TextInputRules.Allows(TextCharacterSet.LettersOrDigits, rune))
                    && (!Rune.IsDigit(rune) || TextInputRules.Allows(TextCharacterSet.DecimalNumber, rune))
                    && (!hex || printable);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that rules take a character only when their set and their list of allowed characters both do.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AllowsWithRules_AnyCharacter_NeedsTheSetAndTheList()
    {
        var checkedCases = 0;
        Gen.Select(Rules, Runes).Sample(
            (rules, rune) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = TextInputRules.Allows(rules.Set, rune) && (rules.Allowed is null || rules.Allowed.Contains(rune));
                return TextInputRules.Allows(rules, rune) == expected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that elements are counted as the platform counts the characters a person sees.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Elements_AnyText_AgreesWithTheTextElementCount()
    {
        var checkedCases = 0;
        Texts.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return TextInputRules.Elements(text) == new StringInfo(text).LengthInTextElements;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that casing does nothing for no casing, agrees with the invariant case of the character, and that the single unit overload agrees with the whole character one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Cased_AnyCharacter_AgreesWithTheInvariantCase()
    {
        var checkedCases = 0;
        Gen.Select(Casings, Runes).Sample(
            (casing, rune) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var expected = casing switch
                {
                    TextCasing.Upper => Rune.ToUpperInvariant(rune),
                    TextCasing.Lower => Rune.ToLowerInvariant(rune),
                    _ => rune,
                };
                var unit = rune.IsBmp ? (char)rune.Value : default;
                var unitExpected = casing switch
                {
                    TextCasing.Upper => char.ToUpperInvariant(unit),
                    TextCasing.Lower => char.ToLowerInvariant(unit),
                    _ => unit,
                };
                return TextInputRules.Cased(casing, rune) == expected && TextInputRules.Cased(casing, unit) == unitExpected;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the room left for an edit of plain letters is what the limit leaves once the text outside the edit is kept, and no limit leaves unlimited room.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Room_AnyEditOfPlainLetters_IsWhatTheLimitLeaves()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-1, MostLength], Gen.String[Gen.Char['a', 'z'], 0, MostLength], Gen.Int[0, MostLength], Gen.Int[0, MostLength], Gen.Int[0, MostLength]).Sample(
            (limit, text, first, second, insert) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var start = Math.Min(first, text.Length);
                var end = Math.Clamp(Math.Max(first, second), start, text.Length);
                var rules = new TextRules(limit, TextCasing.None, TextCharacterSet.Any, null);
                var kept = text.Length - (end - start);
                var room = TextInputRules.Room(rules, text, start, end, insert);
                return limit <= 0 || kept + insert <= limit ? room == int.MaxValue : room == Math.Max(0, limit - kept);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that shaped text has only characters the rules allow, is no more than the limit in elements, and shaping it again changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Shape_AnyTextAndRules_KeepsOnlyWhatTheRulesAllow()
    {
        var checkedCases = 0;
        Gen.Select(Rules, Texts, Gen.Bool).Sample(
            (rules, text, lineBreaks) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var shaped = TextInputRules.Shape(rules, text, lineBreaks);
                var allowed = shaped.EnumerateRunes().All(rune => TextInputRules.Allows(rules, rune) || (lineBreaks && rune.Value == '\n'));
                var fits = rules.MaxLength <= 0 || TextInputRules.Elements(shaped) <= rules.MaxLength;
                var settled = TextInputRules.Shape(rules, shaped, lineBreaks) == shaped;
                return allowed && fits && settled && (rules.IsActive || ReferenceEquals(shaped, text));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that the span form reports a refused character exactly when one was kept out, and a refused length exactly when the room cut the text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ShapeIntoASpan_AnyTextAndRoom_ReportsWhatWasKeptOut()
    {
        var checkedCases = 0;
        Gen.Select(Rules, Texts, Gen.Int[0, MostLength]).Sample(
            (rules, text, room) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var whole = new char[text.Length + Slack];
                var all = TextInputRules.Shape(rules, text, whole, true, int.MaxValue, out var first);
                var cut = new char[text.Length + Slack];
                var kept = TextInputRules.Shape(rules, text, cut, true, room, out var second);
                var length = (second & TextRefusal.Length) != 0;
                return (first & TextRefusal.Length) == 0
                    && (second & TextRefusal.Character) == (first & TextRefusal.Character)
                    && length == (kept < all)
                    && (length || kept == all)
                    && cut.AsSpan(0, kept).SequenceEqual(whole.AsSpan(0, kept));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that missing rules or text are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_MissingRulesOrText_AreRefused()
    {
        using (Assert.Multiple())
        {
            await Assert.That(static () => TextInputRules.Allows(null!, new('a'))).Throws<ArgumentNullException>();
            await Assert.That(static () => TextInputRules.Room(null!, string.Empty, 0, 0, 0)).Throws<ArgumentNullException>();
            await Assert.That(static () => TextInputRules.Room(TextRules.None, null!, 0, 0, 0)).Throws<ArgumentNullException>();
            await Assert.That(static () => TextInputRules.Shape(null!, string.Empty, false)).Throws<ArgumentNullException>();
            await Assert.That(static () => TextInputRules.Shape(TextRules.None, null!, false)).Throws<ArgumentNullException>();
        }
    }
}
