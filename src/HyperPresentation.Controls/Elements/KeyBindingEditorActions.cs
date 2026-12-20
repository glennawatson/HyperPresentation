// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Diagnostics;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>What the controls of the key binding editor do: record keys, explain a clash and fix it in one step, reset, undo and search.</summary>
public static class KeyBindingEditorActions
{
    /// <summary>Connects the controls that stay and the registry to what they do.</summary>
    /// <param name="state">The editor's state.</param>
    public static void Wire(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var parts = state.Parts;
        var onError = LogMessages.SignalFailures(ElementChanges.LoggerOf(state.Editor));
        state.Subscriptions.Add(state.Registry.ActionsChanged.SubscribeSafe(_ => Post(state, KeyBindingEditorBuilder.BuildRows), onError));
        state.Subscriptions.Add(state.Registry.Changed.SubscribeSafe(_ => Post(state, KeyBindingEditorView.Refresh), onError));
        state.Subscriptions.Add(parts.Undo.Clicked.SubscribeSafe(_ => Undo(state), onError));
        state.Subscriptions.Add(parts.ResetAll.Clicked.SubscribeSafe(_ => ResetAll(state), onError));
        state.Subscriptions.Add(parts.ClearSearch.Clicked.SubscribeSafe(_ => ClearSearch(state), onError));
        state.Subscriptions.Add(parts.Search.TextChanged.SubscribeSafe(_ => KeyBindingEditorView.ApplySearch(state), onError));
        state.Subscriptions.Add(parts.Finder.ShortcutChanged.SubscribeSafe(_ => KeyBindingEditorView.ApplySearch(state), onError));
        state.Subscriptions.Add(parts.Recorder.ShortcutChanged.SubscribeSafe(chord => KeyBindingEditorRecording.Record(state, chord), onError));
        state.Subscriptions.Add(parts.Recorder.Cancelled.SubscribeSafe(_ => KeyBindingEditorRecording.Cancel(state), onError));
        state.Subscriptions.Add(parts.RecorderCancel.Clicked.SubscribeSafe(_ => KeyBindingEditorRecording.Cancel(state), onError));
        state.Subscriptions.Add(parts.ConflictUse.Clicked.SubscribeSafe(_ => KeyBindingEditorRecording.UseConflicting(state), onError));
        state.Subscriptions.Add(parts.ConflictKeep.Clicked.SubscribeSafe(_ => KeyBindingEditorRecording.KeepConflicting(state), onError));
    }

    /// <summary>Takes an action back to its default keys.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="id">The action's id.</param>
    public static void Reset(KeyBindingEditorState state, string id)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(id);
        _ = state.Registry.Reset(id);
        var binding = KeyBindingEditorView.BindingOf(state, id);
        var conventions = KeyBindingEditorBuilder.ConventionsOf(state.Editor);
        Say(state, $"{binding.Action.Label} is back to its default, {KeyBindingEditorText.ChordsText(conventions, binding.Chords)}.");
    }

    /// <summary>Shows a sentence in the status line and has screen readers speak it.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="message">The sentence.</param>
    public static void Say(KeyBindingEditorState state, string message)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(message);
        state.Parts.Status.Text = KeyBindingEditorText.Plain(message);
        state.Parts.Status.IsVisible = true;
        Announce(state, message);
    }

    /// <summary>Has screen readers speak a sentence that is already shown in a panel of its own, so it is not written twice.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="message">The sentence.</param>
    public static void Announce(KeyBindingEditorState state, string message)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(message);
        ElementChanges.Owner(state.Editor)?.Reader?.Announce(message);
    }

    /// <summary>Brings the editor up to date on the window's thread, posting the work when the registry changed on another.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="update">Brings part of the editor up to date.</param>
    private static void Post(KeyBindingEditorState state, Action<KeyBindingEditorState> update)
    {
        if (state.Context is null || ReferenceEquals(SynchronizationContext.Current, state.Context))
        {
            update(state);
            return;
        }

        state.Context.Post(static posted => ((PostedUpdate)posted!).Update(((PostedUpdate)posted).State), new PostedUpdate(state, update));
    }

    /// <summary>Takes back the last change; the button is only enabled while there is one.</summary>
    /// <param name="state">The editor's state.</param>
    private static void Undo(KeyBindingEditorState state)
    {
        _ = state.Registry.Undo();
        Say(state, "Undid the last change.");
    }

    /// <summary>Resets every action and says it can be undone.</summary>
    /// <param name="state">The editor's state.</param>
    private static void ResetAll(KeyBindingEditorState state)
    {
        if (state.Registry.ResetAll())
        {
            Say(state, "Every shortcut is back to its default. You can undo this.");
        }
    }

    /// <summary>Clears both search boxes.</summary>
    /// <param name="state">The editor's state.</param>
    private static void ClearSearch(KeyBindingEditorState state)
    {
        state.Parts.Search.Edit(string.Empty, 0);
        state.Parts.Finder.Shortcut = default;
        KeyBindingEditorView.ApplySearch(state);
        Say(state, "Search cleared.");
    }

    /// <summary>An update of the editor waiting for the window's thread.</summary>
    /// <param name="State">The editor's state.</param>
    /// <param name="Update">Brings part of the editor up to date.</param>
    private sealed record PostedUpdate(KeyBindingEditorState State, Action<KeyBindingEditorState> Update);
}
