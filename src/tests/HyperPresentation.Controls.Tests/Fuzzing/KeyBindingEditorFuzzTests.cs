// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the key binding editor's helpers against any run of recording, conflicts, resets, undo and searching.</summary>
public sealed class KeyBindingEditorFuzzTests
{
    /// <summary>The number of actions in the registry.</summary>
    private const int Actions = 4;

    /// <summary>The number of actions that are in the file category.</summary>
    private const int FileActions = 2;

    /// <summary>The most steps in a run.</summary>
    private const int MostSteps = 16;

    /// <summary>The category of the first two actions.</summary>
    private const string Files = "File";

    /// <summary>The category of the others.</summary>
    private const string Edits = "Edit";

    /// <summary>The keys chords are made from, few enough that chords often meet.</summary>
    private static readonly Key[] Keys = [Key.A, Key.B, Key.C];

    /// <summary>The kinds of step in a run.</summary>
    private enum EditorAction
    {
        /// <summary>Recording starts for an action.</summary>
        Start = 0,

        /// <summary>A chord is recorded.</summary>
        Record = 1,

        /// <summary>Recording is cancelled.</summary>
        Cancel = 2,

        /// <summary>The conflicting chord is taken for the action.</summary>
        Use = 3,

        /// <summary>The conflicting chord is left with its action.</summary>
        Keep = 4,

        /// <summary>An action is reset.</summary>
        Reset = 5,

        /// <summary>The registry is undone.</summary>
        Undo = 6,

        /// <summary>The search text is set and applied.</summary>
        Search = 7,

        /// <summary>The editor is refreshed.</summary>
        Refresh = 8,
    }

    /// <summary>Gets a chord from the few keys and the two kinds of modifier, or none.</summary>
    private static Gen<KeyChord> Chords { get; } = Gen.Frequency(
        (FuzzCounts.Common, Gen.Select(Gen.OneOf(Keys), Gen.OneOf(KeyModifiers.None, KeyModifiers.Control), static (key, held) => new KeyChord(key, held))),
        (FuzzCounts.Rare, Gen.Const(default(KeyChord))));

    /// <summary>Gets one step.</summary>
    private static Gen<EditorStep> Steps { get; } = Gen.Select(
        Gen.Enum<EditorAction>(),
        Gen.Int[0, Actions - 1],
        Chords,
        Gen.OneOf("a", "Action 1", "zzz", string.Empty, "FILE"),
        static (action, pick, chord, text) => new EditorStep(action, pick, chord, text));

    /// <summary>Verifies that after any run recording and conflicts name real actions, show their panels exactly then, never both, and a refresh matches the registry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_KeepsRecordingAndConflictsConsistent()
    {
        var checkedCases = 0;
        Gen.Select(Chords.Array[Actions], Steps.Array[1, MostSteps]).Sample(
            (defaults, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new KeyBindingEditor();
                using var registry = Registry(defaults);
                KeyBindingEditorBuilder.Clear(editor);
                var state = new KeyBindingEditorState(editor, registry, KeyBindingEditorBuilder.BuildParts(editor), null);
                KeyBindingEditorActions.Wire(state);
                KeyBindingEditorBuilder.BuildRows(state);
                KeyBindingEditorView.Refresh(state);
                foreach (var step in steps)
                {
                    Act(state, step);
                    if (!Sound(state, step))
                    {
                        return false;
                    }
                }

                state.Dispose();
                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Verifies an action that is not in the registry is refused with the documented exception, and nothing is changed by it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task UnknownAction_IsRefusedAndChangesNothing()
    {
        var checkedCases = 0;
        Gen.String[Gen.Char['a', 'z'], 1, ChartInputs.MostLabels].Sample(
            id =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var editor = new KeyBindingEditor();
                using var registry = Registry(new KeyChord[Actions]);
                KeyBindingEditorBuilder.Clear(editor);
                var state = new KeyBindingEditorState(editor, registry, KeyBindingEditorBuilder.BuildParts(editor), null);
                KeyBindingEditorBuilder.BuildRows(state);
                var refused = false;
                try
                {
                    KeyBindingEditorRecording.Start(state, id);
                }
                catch (ArgumentOutOfRangeException)
                {
                    refused = true;
                }

                state.Dispose();
                return refused && state.RecordingId.Length == 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes a registry of four actions with the given first chords.</summary>
    /// <param name="defaults">The chord of each action; none means no chord.</param>
    /// <returns>The registry.</returns>
    private static KeyBindingRegistry Registry(KeyChord[] defaults)
    {
        var registry = new KeyBindingRegistry();
        for (var i = 0; i < Actions; i++)
        {
            registry.Define(KeyAction.ForApp(IdOf(i), $"Action {i}", i < FileActions ? Files : Edits, "Does the action.", defaults[i]));
        }

        return registry;
    }

    /// <summary>Gets the id of the action at a place.</summary>
    /// <param name="index">The place.</param>
    /// <returns>The id.</returns>
    private static string IdOf(int index) => $"action.{index}";

    /// <summary>Does one step to the editor.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="step">The step.</param>
    private static void Act(KeyBindingEditorState state, EditorStep step)
    {
        var id = IdOf(step.Pick);
        switch (step.Action)
        {
            case EditorAction.Start:
            {
                KeyBindingEditorRecording.Start(state, id);
                break;
            }

            case EditorAction.Record:
            {
                KeyBindingEditorRecording.Record(state, step.Chord);
                break;
            }

            case EditorAction.Cancel:
            {
                KeyBindingEditorRecording.Cancel(state);
                break;
            }

            case EditorAction.Use:
            {
                KeyBindingEditorRecording.UseConflicting(state);
                break;
            }

            case EditorAction.Keep:
            {
                KeyBindingEditorRecording.KeepConflicting(state);
                break;
            }

            default:
            {
                ActOnTheView(state, step, id);
                break;
            }
        }
    }

    /// <summary>Does a step that resets, undoes, searches or refreshes.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="step">The step.</param>
    /// <param name="id">The id of the action the step is for.</param>
    private static void ActOnTheView(KeyBindingEditorState state, EditorStep step, string id)
    {
        switch (step.Action)
        {
            case EditorAction.Reset:
            {
                KeyBindingEditorActions.Reset(state, id);
                break;
            }

            case EditorAction.Undo:
            {
                _ = state.Registry.Undo();
                break;
            }

            case EditorAction.Search:
            {
                state.Parts.Search.Text = step.Text;
                KeyBindingEditorView.ApplySearch(state);
                break;
            }

            default:
            {
                KeyBindingEditorView.Refresh(state);
                break;
            }
        }
    }

    /// <summary>Checks what must hold after every step.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="step">The step just done.</param>
    /// <returns><see langword="true"/> when it holds.</returns>
    private static bool Sound(KeyBindingEditorState state, EditorStep step) =>
        Named(state) && Shown(state) && state.Rows.Count == state.Registry.Snapshot.Bindings.Length && (step.Action != EditorAction.Refresh || Refreshed(state));

    /// <summary>Checks the recording and the conflict, when there are any, name actions in the registry.</summary>
    /// <param name="state">The editor's state.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Named(KeyBindingEditorState state)
    {
        var snapshot = state.Registry.Snapshot;
        return (state.RecordingId.Length == 0 || snapshot.IndexOf(state.RecordingId) >= 0) && (state.ConflictId.Length == 0 || snapshot.IndexOf(state.ConflictId) >= 0);
    }

    /// <summary>Checks the recorder and conflict panels show exactly when there is a recording or a conflict, and never together.</summary>
    /// <param name="state">The editor's state.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Shown(KeyBindingEditorState state)
    {
        var recording = state.RecordingId.Length > 0;
        var conflicting = state.ConflictId.Length > 0;
        return state.Parts.RecorderPanel.IsVisible == recording && state.Parts.ConflictPanel.IsVisible == conflicting && !(recording && conflicting);
    }

    /// <summary>Checks a refresh left each row's reset on exactly when its action is changed, and undo on exactly when the registry can undo.</summary>
    /// <param name="state">The editor's state.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool Refreshed(KeyBindingEditorState state)
    {
        var snapshot = state.Registry.Snapshot;
        return state.Parts.Undo.IsEnabled == state.Registry.CanUndo
            && state.Rows.TrueForAll(row => row.Reset.IsEnabled == snapshot.Bindings[snapshot.IndexOf(row.ActionId)].IsChanged);
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Action">What happens.</param>
    /// <param name="Pick">Which action it is for.</param>
    /// <param name="Chord">The chord, for a recording step.</param>
    /// <param name="Text">The search text, for a search step.</param>
    private sealed record EditorStep(EditorAction Action, int Pick, KeyChord Chord, string Text);
}
