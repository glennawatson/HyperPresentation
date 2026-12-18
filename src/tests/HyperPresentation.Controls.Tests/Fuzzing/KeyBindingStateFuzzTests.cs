// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Tests.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="KeyBindingDraft"/>, <see cref="KeyBindingSnapshot"/>, <see cref="KeyBindingRegistry"/>, <see cref="KeyBindingJson"/> and <see cref="ControlKeyActions"/>.</summary>
public sealed class KeyBindingStateFuzzTests
{
    /// <summary>The distinct actions steps pick from.</summary>
    private const int Picks = 4;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 16;

    /// <summary>The most chords a step gives.</summary>
    private const int MostChords = 3;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>Gets a list of chords, empty ones and repeats included, from a few keys so that they collide.</summary>
    private static Gen<ImmutableArray<KeyChord>> Chords =>
        Gen.OneOf(Gen.OneOf(Gen.Const(new KeyChord(Key.A, default)), Gen.Const(new KeyChord(Key.Up, default)), Gen.Const(default(KeyChord))), KeyBindingTestKit.AnyChord)
            .Array[0, MostChords].Select(ImmutableArray.Create);

    /// <summary>Gets one step against a draft.</summary>
    private static Gen<StepRecord> Steps => Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Picks - 1], Chords, static (kind, pick, chords) => new StepRecord(kind, pick, chords));

    /// <summary>Verifies that after any steps a draft's changes are distinct, never the standard chords, and gone after a full reset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draft_AnySteps_KeepsOnlyRealChanges()
    {
        var checkedCases = 0;
        Steps.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var draft = new KeyBindingDraft(new([], [], 0));
                foreach (var step in steps)
                {
                    if (!Take(draft, step) || !Sound(draft.Build(1)))
                    {
                        return false;
                    }
                }

                var built = draft.Build(steps.Length);
                var written = draft.Overrides();
                var changes = built.Bindings.Count(static one => one.User is not null) + built.Pending.Length;
                var any = draft.ResetAll() == (changes > 0);
                return built.Version == steps.Length && written.Entries.Length == changes && written.Version == KeyBindingJson.CurrentVersion
                    && any && draft.Overrides().Entries.IsEmpty && !draft.ResetAll();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a snapshot's lookups agree with its bindings for any chord.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Snapshot_AnyBindingsAndChord_LooksUpWhatItHolds()
    {
        var checkedCases = 0;
        Gen.Select(Steps.Array[1, MostSteps], KeyBindingTestKit.AnyChord, Gen.Int[0, Picks]).Sample(
            (steps, chord, pick) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var draft = new KeyBindingDraft(new([], [], 0));
                foreach (var step in steps)
                {
                    _ = Take(draft, step);
                }

                var snapshot = draft.Build(1);
                return Finds(snapshot, Name(pick), chord) && ConflictsHold(snapshot, Name(pick), chord);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a registry applies defaults then overrides as the file gives them, and that written files read back the same.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task RegistryAndFile_AnyChords_ApplyAndReadBack()
    {
        var checkedCases = 0;
        var folder = Directory.CreateTempSubdirectory("bindings-fuzz");
        try
        {
            await Gen.Select(Chords, Chords, Gen.Int[0, Picks - 1]).SampleAsync(
                async (standard, user, pick) =>
                {
                    var number = Interlocked.Increment(ref checkedCases);
                    var id = Name(pick);
                    using var registry = new KeyBindingRegistry();
                    registry.ApplyDefaults(KeyBindingFile.Create([KeyBindingEntry.ForChords(id, standard)]));
                    registry.ApplyOverrides(KeyBindingFile.Create([KeyBindingEntry.ForChords(id, user)]));
                    var applied = registry.Snapshot.TryGet(id, out var binding) && binding.Standard.SequenceEqual(Kept(standard)) && binding.Chords.SequenceEqual(Kept(user));

                    var path = Path.Combine(folder.FullName, $"{number}.json");
                    var exported = registry.ExportOverrides();
                    await KeyBindingJson.WriteFileAsync(exported, path, CancellationToken.None).ConfigureAwait(false);
                    var read = await KeyBindingJson.ReadFileAsync(path, CancellationToken.None).ConfigureAwait(false);
                    var same = read.Entries.Length == exported.Entries.Length
                        && read.Entries.Zip(exported.Entries).All(static both => both.First.Action == both.Second.Action && both.First.Chords!.Value.SequenceEqual(both.Second.Chords!.Value));
                    return applied && same;
                },
                iter: FuzzCounts.CostlyIterations).ConfigureAwait(false);
        }
        finally
        {
            folder.Delete(true);
        }

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that every built-in action has its own id and one of the named categories, and every category holds some action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task ControlKeyActions_AnyAction_IsInANamedCategory()
    {
        string[] categories =
        [
            ControlKeyActions.Moving, ControlKeyActions.Choosing, ControlKeyActions.Editing, ControlKeyActions.Switching, ControlKeyActions.Menus, ControlKeyActions.Zoom,
        ];
        var actions = ControlKeyActions.All;
        var checkedCases = 0;
        Gen.Int[0, actions.Length - 1].Sample(
            at =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var action = actions[at];
                return categories.Contains(action.Category) && action.Label.Length > 0 && actions.Count(one => one.Id == action.Id) == 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
        await Assert.That(Array.TrueForAll(categories, category => actions.Any(one => one.Category == category))).IsTrue();
    }

    /// <summary>Gets the id of a pick.</summary>
    /// <param name="pick">The pick.</param>
    /// <returns>The id.</returns>
    private static string Name(int pick) => $"action{pick}";

    /// <summary>Gets the chords an action keeps of those given: the real ones, each once.</summary>
    /// <param name="chords">The chords.</param>
    /// <returns>The chords kept.</returns>
    private static IEnumerable<KeyChord> Kept(ImmutableArray<KeyChord> chords) => chords.Where(static chord => !chord.IsEmpty).Distinct();

    /// <summary>Takes one step and checks what it reports.</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether the report is right.</returns>
    private static bool Take(KeyBindingDraft draft, in StepRecord step)
    {
        var id = Name(step.Pick);
        var at = draft.IndexOf(id);
        var before = draft.Build(0);
        switch (step.Kind)
        {
            case 0:
            {
                _ = draft.Define(new(id, id, id, id, KeyScopes.App, step.Chords));
                return draft.IndexOf(id) >= 0;
            }

            case 1:
            {
                var changed = draft.SetChords(id, step.Chords);
                return at < 0 ? !changed : draft.Build(0).Bindings[at].Chords.SequenceEqual(Kept(step.Chords));
            }

            case 1 + 1:
            {
                return draft.Reset(id) == (at >= 0 && before.Bindings[at].User is not null) && (at < 0 || draft.Build(0).Bindings[at].User is null);
            }

            case 1 + 1 + 1:
            {
                draft.ApplyDefaults(KeyBindingFile.Create([KeyBindingEntry.ForChords(id, step.Chords)]));
                return draft.IndexOf(id) >= 0;
            }

            default:
            {
                draft.ApplyOverrides(KeyBindingFile.Create([KeyBindingEntry.ForChords(id, step.Chords)]));
                var after = draft.Build(0);
                return at >= 0 ? after.Bindings[at].Chords.SequenceEqual(Kept(step.Chords)) : after.Pending.Any(one => one.Action == id);
            }
        }
    }

    /// <summary>Tells whether no binding lists its standard chords as a change.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <returns>Whether none does.</returns>
    private static bool Sound(KeyBindingSnapshot snapshot) =>
        snapshot.Bindings.All(static one => one.User is not { } user || !user.SequenceEqual(one.Standard))
        && snapshot.Bindings.Select(static one => one.Action.Id).Distinct().Count() == snapshot.Bindings.Length;

    /// <summary>Tells whether a snapshot's lookups find what it holds.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="id">The id looked for.</param>
    /// <param name="chord">The chord pressed.</param>
    /// <returns>Whether they do.</returns>
    private static bool Finds(KeyBindingSnapshot snapshot, string id, KeyChord chord)
    {
        var found = snapshot.Find(KeyScopes.App, chord);
        var hosted = snapshot.FindHostAction(chord);
        var scoped = snapshot.Bindings.IsEmpty || snapshot.Scopes.Contains(KeyScopes.App);
        var bound = Holds(snapshot, found, chord) && Holds(snapshot, hosted, chord);
        return scoped && bound && ById(snapshot, id) && BySlot(chord) && (KeyBindingSnapshot.SlotOf(chord) >= 0 || (found == -1 && hosted == -1));
    }

    /// <summary>Tells whether a found position is none, or a binding with the chord.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="found">The position.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>Whether it is.</returns>
    private static bool Holds(KeyBindingSnapshot snapshot, int found, KeyChord chord) => found < 0 || snapshot.Bindings[found].Chords.Contains(chord);

    /// <summary>Tells whether the lookups by id agree.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="id">The id.</param>
    /// <returns>Whether they do.</returns>
    private static bool ById(KeyBindingSnapshot snapshot, string id)
    {
        var index = snapshot.IndexOf(id);
        return index == snapshot.IndexOf(id.AsSpan()) && snapshot.TryGet(id, out var binding) == (index >= 0) && (index < 0 || binding == snapshot.Bindings[index]);
    }

    /// <summary>Tells whether a chord with a slot is read back from it.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns>Whether it is.</returns>
    private static bool BySlot(KeyChord chord)
    {
        var slot = KeyBindingSnapshot.SlotOf(chord);
        return slot < KeyBindingSnapshot.Slots && (slot < 0 || KeyBindingSnapshot.ChordOf(slot) == chord);
    }

    /// <summary>Tells whether every conflict a snapshot reports shares the chord.</summary>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="id">The action asked about.</param>
    /// <param name="chord">The chord.</param>
    /// <returns>Whether they do.</returns>
    private static bool ConflictsHold(KeyBindingSnapshot snapshot, string id, KeyChord chord) =>
        snapshot.Conflicts(id, chord).All(one => one.Action.Id != id && one.Chords.Contains(chord))
        && snapshot.AllConflicts().All(static one => one.First.Action.Id != one.Second.Action.Id && one.First.Chords.Contains(one.Chord) && one.Second.Chords.Contains(one.Chord));

    /// <summary>One step against a draft.</summary>
    /// <param name="Kind">What to do.</param>
    /// <param name="Pick">Which action.</param>
    /// <param name="Chords">The chords given.</param>
    private readonly record struct StepRecord(int Kind, int Pick, ImmutableArray<KeyChord> Chords);
}
