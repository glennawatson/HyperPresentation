// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the sentence a screen reader says when part of an edit is kept out of a text field.</summary>
public sealed class TextRefusalsFuzzTests
{
    /// <summary>The highest value of the refusal flags.</summary>
    private const int MostFlags = 7;

    /// <summary>The sentence for a character set the field does not name.</summary>
    private const string AnyCharacter = "That character is not allowed.";

    /// <summary>Gets the refusal flags in every combination, with a number that sets no known flag now and then.</summary>
    private static Gen<TextRefusal> Causes { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Int[0, MostFlags].Select(static flags => (TextRefusal)flags)),
        (FuzzCounts.Rare, Gen.Int.Select(static flags => (TextRefusal)flags)));

    /// <summary>Gets a character set that is defined, or a number that stands for none.</summary>
    private static Gen<TextCharacterSet> Sets { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Enum<TextCharacterSet>()),
        (FuzzCounts.Rare, Gen.Int.Select(static number => (TextCharacterSet)number)));

    /// <summary>Verifies that the field's own message wins, then a character refusal names the set, then a length refusal says the text is at its longest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MessageFor_AnyCauseSetAndOwnMessage_PicksTheMostSpecificSentence()
    {
        var checkedCases = 0;
        Gen.Select(Causes, Sets, ChartInputs.Names).Sample(
            (cause, set, own) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var field = new TextField { CharacterSet = set, RefusalMessage = own };
                var message = TextRefusals.MessageFor(field, cause);
                return message == Expected(cause, set, own) && message.Length > 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that a missing field is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MessageFor_MissingField_IsRefused() =>
        await Assert.That(static () => TextRefusals.MessageFor(null!, TextRefusal.Length)).Throws<ArgumentNullException>();

    /// <summary>Gets the sentence for a cause the plain way.</summary>
    /// <param name="cause">What was kept out.</param>
    /// <param name="set">The field's character set.</param>
    /// <param name="own">The field's own message.</param>
    /// <returns>The sentence.</returns>
    private static string Expected(TextRefusal cause, TextCharacterSet set, string own)
    {
        if (own.Length > 0)
        {
            return own;
        }

        if ((cause & TextRefusal.Character) != 0)
        {
            return set switch
            {
                TextCharacterSet.Digits => "Only digits are allowed.",
                TextCharacterSet.Letters => "Only letters are allowed.",
                TextCharacterSet.LettersOrDigits => "Only letters and digits are allowed.",
                TextCharacterSet.Hexadecimal => "Only hexadecimal digits are allowed.",
                TextCharacterSet.DecimalNumber => "Only numbers are allowed.",
                TextCharacterSet.PrintableAscii => "Only plain keyboard characters are allowed.",
                _ => AnyCharacter,
            };
        }

        return (cause & TextRefusal.Length) != 0 ?"The text is at its longest." : "That change is not allowed.";
    }
}
