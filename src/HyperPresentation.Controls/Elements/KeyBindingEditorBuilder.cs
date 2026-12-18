// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.KeyBindings;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Input;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>Builds the controls of the key binding editor from ordinary elements, so it keeps their keyboard use, screen reader names, focus ring, palette and text scaling.</summary>
public static class KeyBindingEditorBuilder
{
    /// <summary>Gets the platform conventions the editor writes keys with.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The conventions of the editor's window, or those of the environment when it is in none.</returns>
    public static InputConventions ConventionsOf(KeyBindingEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        return ElementChanges.Owner(editor)?.Conventions ?? InputConventions.Gnome;
    }

    /// <summary>Builds the controls that stay and adds them to the editor.</summary>
    /// <param name="editor">The editor.</param>
    /// <returns>The controls.</returns>
    public static KeyBindingEditorParts BuildParts(KeyBindingEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var search = new TextField { Kind = TextFieldKind.Search, Placeholder = KeyBindingEditorText.SearchHint, Grow = 1 };
        var finder = new ShortcutField { Text = KeyBindingEditorText.FindHint, Placeholder = KeyBindingEditorText.FindHint, Grow = 1 };
        var clear = new Button { Text = KeyBindingEditorText.ClearSearch };
        var undo = new Button { Text = KeyBindingEditorText.Undo, IsEnabled = false };
        var resetAll = new Button { Text = KeyBindingEditorText.ResetAll, IsEnabled = false };
        var status = new RichLabel { IsVisible = false };
        var count = new RichLabel();
        var prompt = new RichLabel();
        var recorder = new ShortcutField { Text = KeyBindingEditorText.RecordHint, Placeholder = KeyBindingEditorText.RecordHint, CancelsOnEscape = true, Grow = 1 };
        var recorderCancel = new Button { Text = KeyBindingEditorText.CancelRecording };
        var conflictText = new RichLabel();
        var conflictUse = new Button { Text = "Use these keys" };
        var conflictKeep = new Button { Text = "Keep the old keys" };
        var list = new Column();
        var parts = new KeyBindingEditorParts(
            search,
            finder,
            clear,
            undo,
            resetAll,
            status,
            count,
            Panel(false, prompt, Line(recorder, recorderCancel)),
            prompt,
            recorder,
            recorderCancel,
            Panel(false, conflictText, Flow(conflictUse, conflictKeep)),
            conflictText,
            conflictUse,
            conflictKeep,
            list);
        var body = new ScrollView { Grow = 1 };
        body.Add(list);
        editor.Add(new RichLabel { Text = KeyBindingEditorText.Plain(KeyBindingEditorText.Intro) });
        editor.Add(Line(search, clear));
        editor.Add(Line(finder));
        editor.Add(Flow(undo, resetAll));
        editor.Add(parts.RecorderPanel);
        editor.Add(parts.ConflictPanel);
        editor.Add(status);
        editor.Add(count);
        editor.Add(body);
        return parts;
    }

    /// <summary>Builds the groups and rows of the registry's actions and puts them in the list, in place of any before.</summary>
    /// <param name="state">The editor's state.</param>
    public static void BuildRows(KeyBindingEditorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.ForgetRows();
        Clear(state.Parts.List);
        state.Rows.Clear();
        state.Groups.Clear();
        var groups = KeyBindingQueries.Groups(state.Registry.Snapshot, default);
        var onError = LogMessages.SignalFailures(ElementChanges.LoggerOf(state.Editor));
        foreach (var group in groups)
        {
            var expander = new Expander
            {
                Header = KeyBindingEditorText.CategoryHeader(group.Category, group.Bindings.Length),
                IsExpanded = state.Expanded.TryGetValue(group.Category, out var open) && open,
            };
            foreach (var binding in group.Bindings)
            {
                var row = BuildRow(binding);
                expander.Add(row.Box);
                state.Rows.Add(row);
                Follow(state, row, onError);
            }

            state.Groups.Add(new(group.Category, expander));
            state.Parts.List.Add(expander);
            var category = group.Category;
            state.RowSubscriptions.Add(expander.IsExpandedChanged.SubscribeSafe(isOpen => state.Expanded[category] = isOpen, onError));
        }
    }

    /// <summary>Takes every child out of a panel and disposes it.</summary>
    /// <param name="panel">The panel.</param>
    public static void Clear(IPanel panel)
    {
        ArgumentNullException.ThrowIfNull(panel);
        for (var i = panel.Children.Count - 1; i >= 0; i--)
        {
            var child = panel.Children[i];
            _ = panel.Remove(child);
            child.Dispose();
        }
    }

    /// <summary>Builds one action's controls: its name and keys, a line about it, and the buttons that change or reset it.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The row.</returns>
    private static KeyBindingEditorRow BuildRow(KeyBinding binding)
    {
        var label = binding.Action.Label;
        var chords = new Label();
        var hint = new RichLabel();
        var change = new Button { Text = $"Change {label}" };
        var reset = new Button { Text = $"Reset {label}" };
        var box = new Column();
        box.Add(Flow(new Label { Text = label, Kind = LabelKind.Heading }, chords));
        box.Add(hint);
        box.Add(Flow(change, reset));
        return new(binding.Action.Id, binding.Action.Category, box, chords, hint, change, reset);
    }

    /// <summary>Follows the buttons of a row.</summary>
    /// <param name="state">The editor's state.</param>
    /// <param name="row">The row.</param>
    /// <param name="onError">What to do with a failure of a handler.</param>
    private static void Follow(KeyBindingEditorState state, KeyBindingEditorRow row, Action<Exception> onError)
    {
        var id = row.ActionId;
        state.RowSubscriptions.Add(row.Change.Clicked.SubscribeSafe(_ => KeyBindingEditorRecording.Start(state, id), onError));
        state.RowSubscriptions.Add(row.Reset.Clicked.SubscribeSafe(_ => KeyBindingEditorActions.Reset(state, id), onError));
    }

    /// <summary>Makes a horizontal row of elements.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The row.</returns>
    private static Row Line(params ReadOnlySpan<IElement> children)
    {
        var row = new Row();
        foreach (var child in children)
        {
            row.Add(child);
        }

        return row;
    }

    /// <summary>Makes a line of elements that goes on to the next line when the window is too narrow or the text too large for all of them.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The panel.</returns>
    private static WrapPanel Flow(params ReadOnlySpan<IElement> children)
    {
        var panel = new WrapPanel();
        foreach (var child in children)
        {
            panel.Add(child);
        }

        return panel;
    }

    /// <summary>Makes a column of elements that starts shown or hidden.</summary>
    /// <param name="shown">Whether it starts shown.</param>
    /// <param name="children">The elements.</param>
    /// <returns>The column.</returns>
    private static Column Panel(bool shown, params ReadOnlySpan<IElement> children)
    {
        var column = new Column { IsVisible = shown };
        foreach (var child in children)
        {
            column.Add(child);
        }

        return column;
    }
}
