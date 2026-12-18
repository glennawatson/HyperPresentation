// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="KeyBindingFilter"/> against the plain version of its rule.</summary>
public sealed class KeyBindingFilterFuzzTests
{
    /// <summary>Gets a short text from a few letters and spaces, so that words are found.</summary>
    private static Gen<string> Words { get; } = Gen.OneOf(
        Gen.Const(string.Empty),
        Gen.Const(" "),
        Gen.Const("a"),
        Gen.Const("B"),
        Gen.Const("ab"),
        Gen.Const("a b"),
        Gen.Const("Menu"),
        Gen.Const("menu a"));

    /// <summary>Verifies that an empty filter matches everything, and any filter matches as its words, chord and category say.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Matches_AnyFilterAndBinding_MatchesThePlainRule()
    {
        var checkedCases = 0;
        var chords = Gen.OneOf(Gen.Const(default(KeyChord)), Gen.Const(new KeyChord(Key.A, default)), Gen.Const(new KeyChord(Key.Up, default)));
        Gen.Select(Gen.Select(Words, chords, Words), Words, Words, Words, chords).Sample(
            (asked, label, description, category, held) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var filter = new KeyBindingFilter(asked.Item1, asked.Item2, asked.Item3);
                ImmutableArray<KeyChord> defaults = held.IsEmpty ? [] : [held];
                var binding = new KeyBinding(new("id", label, category, description, KeyScopes.App, defaults), defaults, null);
                string[] texts = [label, description, category, "id"];
                var words = filter.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var plain = (filter.Chord.IsEmpty || binding.Chords.Contains(filter.Chord))
                    && (filter.Category.Length == 0 || string.Equals(category, filter.Category, StringComparison.OrdinalIgnoreCase))
                    && Array.TrueForAll(words, word => Array.Exists(texts, text => text.Contains(word, StringComparison.OrdinalIgnoreCase)));
                var empty = string.IsNullOrWhiteSpace(filter.Text) && filter.Chord.IsEmpty && filter.Category.Length == 0;
                return filter.Matches(binding) == plain && filter.IsEmpty == empty && (!filter.IsEmpty || filter.Matches(binding));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
