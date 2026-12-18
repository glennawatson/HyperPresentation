// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>Records the next chord for an action, explains a clash with another action in plain words, and fixes it in one step.</summary>
public static class KeyBindingEditorRecording
{
    /// <summary>Starts recording the next chord for an action.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="id">The action's id.</param>
    public static void Start(KeyBindingEditorState state, string id)
    {
        ArgumentNullException.ThrowIfNull(state);
        var binding = KeyBindingEditorView.BindingOf(state, id);
        var parts = state.Parts;
        state.RecordingId = id;
        HideConflict(state);
        var prompt = $"Press the new keys for {binding.Action.Label}. Escape cancels. Backspace removes the key.";
        parts.RecorderPrompt.Text = KeyBindingEditorText.Strong(prompt);
        parts.Status.IsVisible = false;

        // The field starts on the action's current keys, so Backspace, which clears them, is a change the field reports.
        parts.Recorder.Shortcut = binding.Chords.IsDefaultOrEmpty ? default : binding.Chords[0];
        parts.RecorderPanel.IsVisible = true;
        ElementChanges.Owner(state.Editor)?.Focus(parts.Recorder);
        KeyBindingEditorActions.Announce(state, prompt);
    }

    /// <summary>Takes the chord the person pressed: sets it, removes the key, or explains the clash.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="chord">The chord; empty when the person removed the key.</param>
    public static void Record(KeyBindingEditorState state, KeyChord chord)
    {
        ArgumentNullException.ThrowIfNull(state);
        var id = state.RecordingId;
        if (id.Length == 0)
        {
            return;
        }

        var binding = KeyBindingEditorView.BindingOf(state, id);
        var others = state.Registry.Snapshot.Conflicts(id, chord);
        if (!others.IsDefaultOrEmpty)
        {
            ShowConflict(state, binding, chord, others);
            return;
        }

        Stop(state);
        _ = state.Registry.Set(id, chord.IsEmpty ? [] : [chord]);
        KeyBindingEditorActions.Say(state, Result(KeyBindingEditorBuilder.ConventionsOf(state.Editor), binding.Action.Label, chord));
        Focus(state, id);
    }

    /// <summary>Stops recording and leaves the action as it was.</summary>
    /// <param name="state">The editor's state.</param>
    public static void Cancel(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var id = state.RecordingId;
        if (id.Length == 0)
        {
            return;
        }

        Stop(state);
        KeyBindingEditorActions.Say(state, $"Cancelled. {KeyBindingEditorView.BindingOf(state, id).Action.Label} keeps its keys.");
        Focus(state, id);
    }

    /// <summary>Gives the chord to the action being changed and takes it from the actions that had it.</summary>
    /// <param name="state">The editor's state.</param>
    public static void UseConflicting(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var id = state.ConflictId;
        if (id.Length == 0)
        {
            return;
        }

        var chord = state.ConflictChord;
        var binding = KeyBindingEditorView.BindingOf(state, id);
        var others = state.Registry.Snapshot.Conflicts(id, chord);
        _ = state.Registry.Take(id, chord);
        HideConflict(state);
        var conventions = KeyBindingEditorBuilder.ConventionsOf(state.Editor);
        KeyBindingEditorActions.Say(state, $"{binding.Action.Label} now uses {KeyChordText.Readable(conventions, chord)}. {KeyBindingEditorText.Names(others)} has no key for it.");
        Focus(state, id);
    }

    /// <summary>Leaves the chord with the action that has it.</summary>
    /// <param name="state">The editor's state.</param>
    public static void KeepConflicting(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var id = state.ConflictId;
        if (id.Length == 0)
        {
            return;
        }

        HideConflict(state);
        KeyBindingEditorActions.Say(state, $"Nothing changed. {KeyBindingEditorView.BindingOf(state, id).Action.Label} keeps its keys.");
        Focus(state, id);
    }

    /// <summary>Writes what happened after a chord was set.</summary>
    /// <param name="conventions">The platform's conventions.</param>
    /// <param name="label">The action's label.</param>
    /// <param name="chord">The chord, or empty when the key was removed.</param>
    /// <returns>The sentence.</returns>
    private static string Result(in InputConventions conventions, string label, KeyChord chord)
    {
        if (chord.IsEmpty)
        {
            return $"{label} has no key now.";
        }

        var written = $"{label} is now {KeyChordText.Readable(conventions, chord)}.";
        return KeyBindingQueries.TypesText(chord) ? $"{written} Note: this key also types text in a text box." : written;
    }

    /// <summary>Shows the clash and its one-step fix, and puts the keyboard on the fix.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="binding">The action being changed.</param>
    /// <param name="chord">The chord pressed.</param>
    /// <param name="others">The actions that have it.</param>
    private static void ShowConflict(KeyBindingEditorState state, KeyBinding binding, KeyChord chord, ImmutableArray<KeyBinding> others)
    {
        var conventions = KeyBindingEditorBuilder.ConventionsOf(state.Editor);
        var parts = state.Parts;
        Stop(state);
        state.ConflictId = binding.Action.Id;
        state.ConflictChord = chord;
        var explanation = KeyBindingEditorText.ConflictText(conventions, chord, binding.Action.Label, others);
        parts.ConflictText.Text = KeyBindingEditorText.Strong(explanation);
        parts.Status.IsVisible = false;
        parts.ConflictUse.Text = $"Use {KeyChordText.Readable(conventions, chord)} for {binding.Action.Label}";
        parts.ConflictKeep.Text = $"Keep {KeyBindingEditorText.Names(others)}";
        parts.ConflictPanel.IsVisible = true;
        ElementChanges.Owner(state.Editor)?.Focus(parts.ConflictUse);
        KeyBindingEditorActions.Announce(state, explanation);
    }

    /// <summary>Hides the clash panel and forgets the clash.</summary>
    /// <param name="state">The editor's state.</param>
    private static void HideConflict(KeyBindingEditorState state)
    {
        state.ConflictId = string.Empty;
        state.ConflictChord = default;
        state.Parts.ConflictPanel.IsVisible = false;
    }

    /// <summary>Hides the recording panel and forgets the action.</summary>
    /// <param name="state">The editor's state.</param>
    private static void Stop(KeyBindingEditorState state)
    {
        state.RecordingId = string.Empty;
        state.Parts.RecorderPanel.IsVisible = false;
    }

    /// <summary>Puts the keyboard back on an action's Change button, so the person is where they were.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="id">The action's id.</param>
    private static void Focus(KeyBindingEditorState state, string id)
    {
        var row = state.Rows.Find(shown => string.Equals(shown.ActionId, id, StringComparison.Ordinal))!;
        ElementChanges.Owner(state.Editor)?.Focus(row.Change);
    }
}
