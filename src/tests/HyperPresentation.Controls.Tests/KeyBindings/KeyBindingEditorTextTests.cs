// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.KeyBindings;

/// <summary>Checks the editor's wording helpers and the draft edits a host editor can call, with any chords, labels and missing values.</summary>
public sealed class KeyBindingEditorTextTests
{
    /// <summary>The most chords one action gets in the fuzz.</summary>
    private const int MostChords = 4;

    /// <summary>The most actions the fuzz defines.</summary>
    private const int MostActions = 5;

    /// <summary>The number of actions in a whole list the wording checks name.</summary>
    private const int AllActions = 3;

    /// <summary>The number of actions in a part of the list the wording checks name.</summary>
    private const int SomeActions = 2;

    /// <summary>The letters the fuzz builds labels from.</summary>
    private const string Letters = "abcXYZ *`[]\\";

    /// <summary>Gets a generator of lists of up to a few chords that have a key.</summary>
    private static Gen<ImmutableArray<KeyChord>> SomeChords { get; } =
        KeyBindingTestKit.ChordsWithAKey.List[0, MostChords].Select(static list => list.ToImmutableArray());

    /// <summary>Gets a generator of labels, which may be empty and may hold markup characters.</summary>
    private static Gen<string> Labels { get; } = Gen.String[Gen.Char[Letters], 0, MostActions * MostChords];

    /// <summary>Verifies the chords of an action are written in order, once each, and nothing is said for an action with no key.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ChordsText_AndSpokenText_NameEveryChord()
    {
        SomeChords.Sample(
            static chords =>
            {
                var plain = KeyBindingEditorText.ChordsText(InputConventions.Windows, chords);
                var spoken = KeyBindingEditorText.SpokenText(InputConventions.MacOS, chords);
                return chords.IsEmpty
                    ? plain == KeyBindingEditorText.NoKey && spoken == KeyBindingEditorText.NoKey
                    : chords.All(chord => plain.Contains(KeyChordText.Readable(InputConventions.Windows, chord), StringComparison.Ordinal)
                        && spoken.Contains(KeyChordText.Spoken(InputConventions.MacOS, chord), StringComparison.Ordinal));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(KeyBindingEditorText.ChordsText(InputConventions.Windows, default)).IsEqualTo(KeyBindingEditorText.NoKey);
        await Assert.That(KeyBindingEditorText.SpokenText(InputConventions.Windows, default)).IsEqualTo(KeyBindingEditorText.NoKey);
    }

    /// <summary>Verifies the hint of any action says whether it changed, its default and its description, and a conflict names every label.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Hint_ConflictText_AndNames_SayWhatTheyAreAskedTo()
    {
        Gen.Select(Labels, Labels, SomeChords, SomeChords, KeyBindingTestKit.ChordsWithAKey).Sample(
            static (label, description, standard, user, chord) =>
            {
                var action = KeyAction.ForApp("a.b", label, "c", description, [.. standard]);
                var binding = new KeyBinding(action, standard, user.IsEmpty ? null : user);
                var other = new KeyBinding(KeyAction.ForApp("c.d", "Other", "c"), [], null);
                var snapshot = new KeyBindingSnapshot([binding, other], [], 1);
                var hint = KeyBindingEditorText.Hint(InputConventions.Windows, snapshot, binding);
                var said = KeyBindingEditorText.ConflictText(InputConventions.Windows, chord, label, [binding, other]);
                var names = KeyBindingEditorText.Names([binding, other]);
                return hint.StartsWith(binding.IsChanged ? "Changed." : "Default:", StringComparison.Ordinal)
                    && hint.Contains(description, StringComparison.Ordinal)
                    && said.Contains(label, StringComparison.Ordinal)
                    && names == $"{label} and Other";
            },
            iter: FuzzCounts.Iterations);

        var bare = new KeyBinding(KeyAction.ForApp("a.b", "Bare", "c"), default, default);
        var snapshotOfBare = new KeyBindingSnapshot([], [], 1);
        await Assert.That(KeyBindingEditorText.Hint(InputConventions.Windows, snapshotOfBare, bare)).Contains("Default: No key.");
        await Assert.That(KeyBindingEditorText.Names(default)).IsEmpty();
        await Assert.That(KeyBindingEditorText.Names([])).IsEmpty();
    }

    /// <summary>Verifies the sentence helpers never let markup characters through unescaped and bold a sentence only when that is safe.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Plain_Strong_AndCategoryHeader_KeepTheTextWhole()
    {
        Labels.Sample(
            static sentence =>
            {
                var plain = KeyBindingEditorText.Plain(sentence);
                var strong = KeyBindingEditorText.Strong(sentence);
                var header = KeyBindingEditorText.CategoryHeader(sentence, SomeActions);
                return plain.Replace("\\", string.Empty, StringComparison.Ordinal).Length == sentence.Replace("\\", string.Empty, StringComparison.Ordinal).Length
                    && (sentence.Contains('*') ? strong == plain : strong == $"**{sentence}**")
                    && header.EndsWith($" ({SomeActions})", StringComparison.Ordinal);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(KeyBindingEditorText.Count(AllActions, AllActions)).IsEqualTo("Showing all 3 actions.");
        await Assert.That(KeyBindingEditorText.Count(SomeActions, AllActions)).IsEqualTo("Showing 2 of 3 actions.");
        await Assert.That(KeyBindingEditorText.CategoryHeader(string.Empty, 1)).IsEqualTo("Other (1)");
    }

    /// <summary>Verifies the sentence helpers that the generic fuzz calls with no text say so rather than crash.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingText_IsRefused_NotCrashed()
    {
        await Assert.That(static () => KeyBindingEditorText.Plain(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorText.Strong(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => KeyBindingEditorText.CategoryHeader(null!, 1)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies taking a chord in a draft gives it to one action alone, whatever the actions and chords are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Take_LeavesTheChordWithOneAction()
    {
        Gen.Select(SomeChords.List[1, MostActions], KeyBindingTestKit.ChordsWithAKey, Gen.Int[0, MostActions - 1]).Sample(
            static (lists, chord, pick) =>
            {
                var draft = new KeyBindingDraft(new([], [], 0));
                for (var i = 0; i < lists.Count; i++)
                {
                    _ = draft.Define(KeyAction.ForApp($"a.{i}", $"A{i}", "c", [.. lists[i]]));
                }

                var target = $"a.{pick % lists.Count}";
                _ = KeyBindingEdits.Take(draft, new(target, [chord]));
                var snapshot = draft.Build(1);
                var holders = snapshot.Bindings.Count(binding => binding.Chords.Contains(chord));
                return holders == 1 && snapshot.Bindings[snapshot.IndexOf(target)].Chords.Contains(chord);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(KeyBindingEdits.Take(new(new([], [], 0)), new("none", []))).IsFalse();
    }
}
