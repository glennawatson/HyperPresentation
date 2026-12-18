// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>Brings the key binding editor's controls up to date with the registry and with what the person searched for.</summary>
public static class KeyBindingEditorView
{
    /// <summary>Updates every row from the registry, applies the search, and enables the buttons that have something to do.</summary>
    /// <param name="state">The editor's state.</param>
    public static void Refresh(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var snapshot = state.Registry.Snapshot;
        var conventions = KeyBindingEditorBuilder.ConventionsOf(state.Editor);
        var anyChanged = false;
        foreach (var row in state.Rows)
        {
            var binding = snapshot.Bindings[snapshot.IndexOf(row.ActionId)];
            Show(row, snapshot, binding, conventions);
            anyChanged |= binding.IsChanged;
        }

        state.Parts.Undo.IsEnabled = state.Registry.CanUndo;
        state.Parts.ResetAll.IsEnabled = anyChanged;
        ApplySearch(state);
    }

    /// <summary>Shows the actions that match the words and the keys searched for, and opens the groups that have a match while a search is on.</summary>
    /// <param name="state">The editor's state.</param>
    public static void ApplySearch(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        var snapshot = state.Registry.Snapshot;
        var filter = new KeyBindingFilter(state.Parts.Search.Text, state.Parts.Finder.Shortcut, string.Empty);
        var shown = 0;
        var visibleCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in state.Rows)
        {
            var visible = filter.Matches(snapshot.Bindings[snapshot.IndexOf(row.ActionId)]);
            row.Box.IsVisible = visible;
            if (!visible)
            {
                continue;
            }

            shown++;
            _ = visibleCategories.Add(row.Category);
        }

        foreach (var group in state.Groups)
        {
            group.Expander.IsVisible = visibleCategories.Contains(group.Category);
            group.Expander.IsExpanded = !filter.IsEmpty || IsKeptOpen(state, group.Category);
        }

        state.Parts.Count.Text = KeyBindingEditorText.Plain(KeyBindingEditorText.Count(shown, state.Rows.Count));
    }

    /// <summary>Finds the binding of an action the editor shows. Every row was made from the registry's own actions, which are never removed.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="id">The action's id.</param>
    /// <returns>The binding.</returns>
    public static KeyBinding BindingOf(KeyBindingEditorState state, string id)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(id);
        var snapshot = state.Registry.Snapshot;
        var index = snapshot.IndexOf(id);
        ArgumentOutOfRangeException.ThrowIfNegative(index, nameof(id));
        return snapshot.Bindings[index];
    }

    /// <summary>Gets whether a category is open when no search is on: only when the person left it open.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="category">The category.</param>
    /// <returns><see langword="true"/> when it is open.</returns>
    private static bool IsKeptOpen(KeyBindingEditorState state, string category) =>
        state.Expanded.TryGetValue(category, out var open) && open;

    /// <summary>Writes an action's current keys and hint into its row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="snapshot">The bindings.</param>
    /// <param name="binding">The action's binding.</param>
    /// <param name="conventions">The platform's conventions.</param>
    private static void Show(KeyBindingEditorRow row, KeyBindingSnapshot snapshot, KeyBinding binding, in InputConventions conventions)
    {
        row.Chords.Text = KeyBindingEditorText.ChordsText(conventions, binding.Chords);
        row.Hint.Text = KeyBindingEditorText.Plain(KeyBindingEditorText.Hint(conventions, snapshot, binding));
        row.Reset.IsEnabled = binding.IsChanged;
        row.Change.ToolTip = $"Change the keys for {binding.Action.Label}. Now: {KeyBindingEditorText.SpokenText(conventions, binding.Chords)}.";
    }
}
