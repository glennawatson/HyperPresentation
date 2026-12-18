// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that the text interner always gives back the characters it was given, and the same string for the same text while it is held.</summary>
public sealed class TextInternerFuzzTests
{
    /// <summary>The largest capacity tried.</summary>
    private const int MostCapacity = 8;

    /// <summary>The most texts in one case.</summary>
    private const int MostTexts = 40;

    /// <summary>Gets texts from a small pool, so repeats are common, with the awkward ones among them.</summary>
    private static Gen<string> Texts { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.OneOf("a", "b", "c", "dd", string.Empty, "\ud800", "\0")),
        (FuzzCounts.Rare, FuzzValues.Text.Select(static text => text ?? string.Empty)));

    /// <summary>Verifies that every text comes back with the same characters, and a text asked for twice in a row comes back as the same string.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTexts_ComeBackWithTheSameCharactersAndAreHeldWhileRepeated()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[-1, MostCapacity], Texts.Array[1, MostTexts]).Sample(
            (capacity, texts) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var interner = new TextInterner(capacity);
                foreach (var text in texts)
                {
                    var first = interner.Intern(text.AsSpan());
                    var second = interner.Intern(text.AsSpan());
                    if (first != text || !ReferenceEquals(first, second))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies that texts fewer than the capacity are all held, so each asked for again is the string given before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TextsWithinTheCapacity_AreAllHeld()
    {
        var checkedCases = 0;
        Gen.Char['a', 'z'].Array[1, MostCapacity].Sample(
            letters =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var interner = new TextInterner(MostCapacity);
                string[] texts = [.. letters.Distinct().Select(static letter => letter.ToString())];
                string[] given = [.. texts.Select(text => interner.Intern(text.AsSpan()))];
                return texts.Select((text, index) => ReferenceEquals(interner.Intern(text.AsSpan()), given[index])).All(static held => held);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }
}
