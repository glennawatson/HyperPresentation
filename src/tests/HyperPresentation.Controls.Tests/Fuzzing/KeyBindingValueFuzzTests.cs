// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Controls.Conventions;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Tests.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Gives the value types of the key binding system generated actions, chords and words.</summary>
public sealed class KeyBindingValueFuzzTests
{
    /// <summary>The most chords in a generated list.</summary>
    private const int MostChords = 4;

    /// <summary>The most bindings in a generated group.</summary>
    private const int MostBindings = 3;

    /// <summary>Gets lists of chords.</summary>
    private static Gen<ImmutableArray<KeyChord>> ChordLists => KeyBindingTestKit.AnyChord.Array[0, MostChords].Select(ImmutableArray.Create);

    /// <summary>Gets text for names, categories and messages, never null.</summary>
    private static Gen<string> Names => FuzzValues.Text.Select(static text => text ?? string.Empty);

    /// <summary>Gets actions with every field set.</summary>
    private static Gen<KeyAction> Actions => Gen.Select(
        Names,
        Names,
        Names,
        Names,
        Names,
        ChordLists,
        static (id, label, category, description, scope, defaults) => new KeyAction(id, label, category, description, scope, defaults));

    /// <summary>Gets bindings of an action, with or without chords the user chose.</summary>
    private static Gen<KeyBinding> Bindings => Gen.Select(
        Actions,
        ChordLists,
        ChordLists.Nullable(),
        static (action, standard, user) => new KeyBinding(action, standard, user));

    /// <summary>Verifies the key words of every preset, and that a key is named in words only the style says: spoken for a few keys, and the written name otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyKey_IsNamedInTheWordsOfItsPreset()
    {
        var checkedCases = 0;
        KeyChordWords[] presets = [KeyChordWords.Stored, KeyChordWords.Plain, KeyChordWords.Mac, KeyChordWords.Spoken, KeyChordWords.SpokenMac];
        Gen.Select(Gen.OneOf(presets), Gen.Enum<Key>()).Sample(
            (words, key) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var name = words.KeyName(key);
                var spoken = words.Names == KeyNameStyle.Spoken;
                var expected = key switch
                {
                    Key.Other => string.Empty,
                    Key.Plus when spoken => "Plus sign",
                    Key.Minus when spoken => "Minus sign",
                    Key.Comma when spoken => "Comma",
                    Key.Period when spoken => "Period",
                    Key.Escape when spoken => "Escape",
                    Key.Delete when spoken => "Delete",
                    _ => ShortcutLabels.NameOf(key),
                };
                return name == expected && words.Shift == "Shift" && words.Control.Length > 0 && words.Alt.Length > 0 && words.Meta.Length > 0;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies actions made for an app have the app scope and the defaults given, with or without a description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAppAction_HasTheAppScopeAndItsDefaults()
    {
        var checkedCases = 0;
        Gen.Select(Names, Names, Names, Names, KeyBindingTestKit.AnyChord.Array[0, MostChords], Gen.Bool).Sample(
            (id, label, category, description, chords, described) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var action = described
                    ? KeyAction.ForApp(id, label, category, description, chords)
                    : KeyAction.ForApp(id, label, category, chords);
                return action.Id == id
                    && action.Label == label
                    && action.Category == category
                    && action.Description == (described ? description : string.Empty)
                    && action.Scope == KeyScopes.App
                    && action.Defaults.SequenceEqual(chords);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a binding has the chords the user chose when there are any, else the standard ones, and says it is changed exactly when the user chose some.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyBinding_UsesTheUsersChordsWhenTheyChoseSome()
    {
        var checkedCases = 0;
        Bindings.Sample(
            binding =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return binding.Chords == (binding.User ?? binding.Standard) && binding.IsChanged == binding.User.HasValue;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies groups, overrides, edits and conflicts hold what they are given and can be taken apart again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValue_HoldsWhatItIsGiven()
    {
        var checkedCases = 0;
        Gen.Select(Names, Bindings.Array[0, MostBindings], ChordLists, KeyBindingTestKit.AnyChord, Bindings, Bindings).Sample(
            (name, bindings, chords, chord, first, second) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var group = new KeyBindingGroup(name, [.. bindings]);
                var over = new KeyOverride(name, chords);
                var edit = new KeyEdit(name, chords);
                var conflict = new KeyConflict(first, second, chord);
                var (editId, editChords) = edit;
                var (action, overChords) = over;
                var (one, two, shared) = conflict;
                return group.Category == name
                    && group.Bindings.SequenceEqual(bindings)
                    && over.Action == name
                    && over.Chords == chords
                    && edit.Id == name
                    && edit.Chords == chords
                    && editId == name
                    && editChords == chords
                    && action == name
                    && overChords == chords
                    && ReferenceEquals(one, first)
                    && ReferenceEquals(two, second)
                    && shared == chord
                    && conflict == new KeyConflict(first, second, chord)
                    && group == group with { Category = name }
                    && edit == edit with { Id = name };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a change names its kind, its action and the snapshot taken, and a file made now has the current version and the entries given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChangeAndFile_HoldWhatTheyAreGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<KeyBindingChangeKind>(), Names, ChordLists, Names, Gen.Int, Gen.Int).Sample(
            (kind, id, chords, action, line, column) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var snapshot = new KeyBindingRegistry().Snapshot;
                var change = new KeyBindingChange(kind, id, snapshot);
                ImmutableArray<KeyBindingEntry> entries = [KeyBindingEntry.ForChords(action, chords)];
                var file = KeyBindingFile.Create(entries);
                var problem = new KeyBindingError(id, line, column, action);
                var read = new KeyBindingRead(file, [problem]);
                return change.Kind == kind
                    && change.ActionId == id
                    && ReferenceEquals(change.Snapshot, snapshot)
                    && file.Version == KeyBindingJson.CurrentVersion
                    && file.Entries == entries
                    && entries[0].Action == action
                    && entries[0].Chords == chords
                    && entries[0].Label is null
                    && read.File == file
                    && read.Errors[0] == problem
                    && ProblemTextIsRight(problem);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Checks an error says its line, its message and, when it has one, its action.</summary>
    /// <param name="problem">The error.</param>
    /// <returns><see langword="true"/> when the text says them.</returns>
    private static bool ProblemTextIsRight(KeyBindingError problem)
    {
        var text = problem.ToString();
        var line = $"Line {problem.Line}";
        return text.StartsWith(line, StringComparison.Ordinal)
            && text.EndsWith(problem.Message, StringComparison.Ordinal)
            && text.Contains($"action \"{problem.Action}\"", StringComparison.Ordinal) == problem.Action.Length > 0;
    }
}
