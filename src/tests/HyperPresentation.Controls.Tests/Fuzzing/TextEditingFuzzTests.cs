// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks how an edit is described to a text field's edit handler, and how the handler's answer becomes the field's new text.</summary>
public sealed class TextEditingFuzzTests
{
    /// <summary>The most pieces in a generated text.</summary>
    private const int MostPieces = 6;

    /// <summary>The pieces texts are built from: plain letters, a character that takes two UTF-16 units, and nothing.</summary>
    private static readonly string[] Pieces = ["a", "b", "ab", "\U0001F600", string.Empty];

    /// <summary>Gets text built from a few pieces, so edits often share a start and an end and sometimes cut a surrogate pair.</summary>
    private static Gen<string> Texts { get; } = Gen.OneOf(Pieces).Array[0, MostPieces].Select(string.Concat);

    /// <summary>Gets the answer a handler gives, with the text a replacement carries.</summary>
    private static Gen<TextEditVerdict> Verdicts { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Const(TextEditVerdict.Accept)),
        (FuzzCounts.Common, Gen.Const(TextEditVerdict.Refuse)),
        (FuzzCounts.Common, Texts.Select(TextEditVerdict.Replace)),
        (FuzzCounts.Rare, Gen.Const(TextEditVerdict.Replace(null))));

    /// <summary>Verifies that the edit handed to the handler turns the current text into the proposed one, covers no more than it has to, and never starts inside a surrogate pair.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Review_AnyTexts_DescribesTheSmallestEditThatIsWholeCharacters()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts, FuzzValues.Int).Sample(
            (current, proposed, caret) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var field = new TextField();
                var seen = default(TextEdit);
                _ = TextEditing.Review(field, (in TextEdit edit) => TakeNote(edit, ref seen), current, proposed, caret);
                return seen.Before == current
                    && seen.After == proposed
                    && string.Concat(current.AsSpan(0, seen.Start), seen.Inserted, current.AsSpan(seen.Start + seen.Length)) == proposed
                    && seen.Removed.SequenceEqual(current.AsSpan(seen.Start, seen.Length))
                    && !SplitsAPair(current, seen.Start)
                    && !SplitsAPair(proposed, seen.Start)
                    && !SplitsAPair(current, seen.Start + seen.Length);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that accepting gives the proposed text and keeps the caret, refusing gives no text and keeps the caret, and replacing puts the replacement where the edit was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Review_AnyVerdict_AcceptsRefusesOrReplaces()
    {
        var checkedCases = 0;
        Gen.Select(Texts, Texts, FuzzValues.Int, Verdicts).Sample(
            (current, proposed, caret, verdict) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var field = new TextField();
                var seen = default(TextEdit);
                var review = TextEditing.Review(field, (in TextEdit edit) => Answer(edit, verdict, ref seen), current, proposed, caret);
                return verdict.Answer switch
                {
                    TextEditAnswer.Refuse => review.Text is null && review.Caret == caret,
                    TextEditAnswer.Replace => Replaced(review, current, seen, verdict.Text ?? string.Empty),
                    _ => review.Text == proposed && review.Caret == caret,
                };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that missing arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Review_MissingArguments_AreRefused()
    {
        using var field = new TextField();
        TextEditHandler accept = static (in TextEdit _) => TextEditVerdict.Accept;

        using (Assert.Multiple())
        {
            await Assert.That(() => TextEditing.Review(null!, accept, string.Empty, string.Empty, 0)).Throws<ArgumentNullException>();
            await Assert.That(() => TextEditing.Review(field, null!, string.Empty, string.Empty, 0)).Throws<ArgumentNullException>();
            await Assert.That(() => TextEditing.Review(field, accept, null!, string.Empty, 0)).Throws<ArgumentNullException>();
            await Assert.That(() => TextEditing.Review(field, accept, string.Empty, null!, 0)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Keeps the edit a handler was shown, and accepts it.</summary>
    /// <param name="edit">The edit.</param>
    /// <param name="seen">Where the edit is kept.</param>
    /// <returns>The verdict to accept.</returns>
    private static TextEditVerdict TakeNote(in TextEdit edit, ref TextEdit seen)
    {
        seen = edit;
        return TextEditVerdict.Accept;
    }

    /// <summary>Keeps the edit a handler was shown, and gives the answer.</summary>
    /// <param name="edit">The edit.</param>
    /// <param name="verdict">The answer to give.</param>
    /// <param name="seen">Where the edit is kept.</param>
    /// <returns>The verdict.</returns>
    private static TextEditVerdict Answer(in TextEdit edit, TextEditVerdict verdict, ref TextEdit seen)
    {
        seen = edit;
        return verdict;
    }

    /// <summary>Checks that a replacement put the new text where the edit was, and the caret after it.</summary>
    /// <param name="review">The outcome.</param>
    /// <param name="current">The text before.</param>
    /// <param name="edit">The edit the handler was shown.</param>
    /// <param name="replacement">What the handler gave.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool Replaced(in TextReview review, string current, in TextEdit edit, string replacement)
    {
        var expected = string.Concat(current.AsSpan(0, edit.Start), replacement, current.AsSpan(edit.Start + edit.Length));
        return review.Text == expected && review.Caret == edit.Start + replacement.Length;
    }

    /// <summary>Gets whether a place in text is between the two halves of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="place">The place.</param>
    /// <returns><see langword="true"/> when a pair is split there.</returns>
    private static bool SplitsAPair(string text, int place) =>
        place > 0 && place < text.Length && char.IsHighSurrogate(text[place - 1]) && char.IsLowSurrogate(text[place]);
}
