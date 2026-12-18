// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Tests.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="KeyBindingQueries"/>: grouping matched bindings and telling which chords type text.</summary>
public sealed class KeyBindingQueriesFuzzTests
{
    /// <summary>The most bindings in a snapshot.</summary>
    private const int MostBindings = 8;

    /// <summary>Gets a short category or label, some differing only in case.</summary>
    private static Gen<string> Words { get; } = Gen.OneOf(Gen.Const(string.Empty), Gen.Const("a"), Gen.Const("A"), Gen.Const("b"), Gen.Const("Menu"));

    /// <summary>Verifies that the groups hold exactly the matched bindings, each under its category, with no category last.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Groups_AnyBindingsAndFilter_HoldExactlyTheMatched()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Select(Words, Words).Array[0, MostBindings], Words, Words).Sample(
            (made, text, category) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var draft = new KeyBindingDraft(new([], [], 0));
                for (var i = 0; i < made.Length; i++)
                {
                    _ = draft.Define(new($"action{i}", made[i].Item1, made[i].Item2, string.Empty, KeyScopes.App, []));
                }

                var snapshot = draft.Build(0);
                var filter = new KeyBindingFilter(text, default, category);
                var groups = KeyBindingQueries.Groups(snapshot, filter);
                string[] listed = [.. groups.SelectMany(static group => group.Bindings).Select(static one => one.Action.Id).Order()];
                string[] matched = [.. snapshot.Bindings.Where(filter.Matches).Select(static one => one.Action.Id).Order()];
                return listed.SequenceEqual(matched)
                    && groups.All(static group => !group.Bindings.IsEmpty && group.Bindings.All(one => string.Equals(one.Action.Category, group.Category, StringComparison.OrdinalIgnoreCase)))
                    && groups.Select(static group => group.Category).SkipWhile(static name => name.Length > 0).Count() <= 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that nothing held with Control, Alt or the system key types text, and that shift alone changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TypesText_AnyChord_IsNeverWithACommandModifier()
    {
        var checkedCases = 0;
        KeyBindingTestKit.AnyChord.Sample(
            chord =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var command = (chord.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;
                var types = KeyBindingQueries.TypesText(chord);
                return (!command || !types) && (command || types == KeyBindingQueries.TypesText(new(chord.Key, KeyModifiers.None)) || chord.IsEmpty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
