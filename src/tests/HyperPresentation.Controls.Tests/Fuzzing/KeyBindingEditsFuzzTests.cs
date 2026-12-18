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

/// <summary>Fuzzes <see cref="KeyBindingEdits"/>: taking a chord from whatever else has it.</summary>
public sealed class KeyBindingEditsFuzzTests
{
    /// <summary>The actions in a draft.</summary>
    private const int Actions = 4;

    /// <summary>The most chords an action has.</summary>
    private const int MostChords = 3;

    /// <summary>Gets chords from a few keys, so that they collide, empty ones included.</summary>
    private static Gen<ImmutableArray<KeyChord>> Chords =>
        Gen.OneOf(Gen.Const(new KeyChord(Key.A, default)), Gen.Const(new KeyChord(Key.Up, default)), Gen.Const(new KeyChord(Key.Down, default)), Gen.Const(default(KeyChord)))
            .Array[0, MostChords].Select(ImmutableArray.Create);

    /// <summary>Verifies that an edit gives an action its chords, takes the first from every other that had it, and does nothing for an unknown action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Take_AnyEdit_MovesTheFirstChord()
    {
        var checkedCases = 0;
        Gen.Select(Chords.Array[Actions], Gen.Int[0, Actions], Chords).Sample(
            (standard, pick, chords) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var draft = new KeyBindingDraft(new([], [], 0));
                for (var i = 0; i < standard.Length; i++)
                {
                    _ = draft.Define(new($"action{i}", "label", "category", string.Empty, KeyScopes.App, standard[i]));
                }

                var id = $"action{pick}";
                var before = draft.Build(0);
                var changed = KeyBindingEdits.Take(draft, new(id, chords));
                var after = draft.Build(0);
                if (pick == Actions)
                {
                    return !changed && after.Bindings.SequenceEqual(before.Bindings);
                }

                KeyChord[] wanted = [.. chords.Where(static one => !one.IsEmpty).Distinct()];
                var first = chords.IsEmpty ? default : chords[0];
                return after.Bindings[pick].Chords.SequenceEqual(wanted) && (first.IsEmpty || after.Conflicts(id, first).IsEmpty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
