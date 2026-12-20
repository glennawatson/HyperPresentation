// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.KeyBindings;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.Elements;

/// <summary>What one key binding editor keeps while it shows a registry: its controls, its rows and what the person is doing.</summary>
/// <param name="editor">The editor.</param>
/// <param name="registry">The registry it shows.</param>
/// <param name="parts">The controls that stay.</param>
/// <param name="sequencer">The sequencer of the window's thread, which changes made on another thread wait for; <see langword="null"/> to follow them at once.</param>
[DebuggerDisplay("KeyBindingEditorState: {Rows.Count} rows, recording {RecordingId}")]
public sealed class KeyBindingEditorState(KeyBindingEditor editor, KeyBindingRegistry registry, KeyBindingEditorParts parts, ContextSequencer? sequencer) : IDisposable
{
    /// <summary>Gets the editor.</summary>
    public KeyBindingEditor Editor { get; } = editor ?? throw new ArgumentNullException(nameof(editor));

    /// <summary>Gets the registry.</summary>
    public KeyBindingRegistry Registry { get; } = registry ?? throw new ArgumentNullException(nameof(registry));

    /// <summary>Gets the controls that stay.</summary>
    public KeyBindingEditorParts Parts { get; } = parts ?? throw new ArgumentNullException(nameof(parts));

    /// <summary>Gets the sequencer changes made on another thread wait for.</summary>
    public ContextSequencer? Sequencer { get; } = sequencer;

    /// <summary>Gets the rows of the actions, in the order they are listed.</summary>
    public List<KeyBindingEditorRow> Rows { get; } = [];

    /// <summary>Gets the groups of the categories, in the order they are listed.</summary>
    public List<KeyBindingEditorGroup> Groups { get; } = [];

    /// <summary>Gets whether each category was left open by the person; a category not here follows the default.</summary>
    public Dictionary<string, bool> Expanded { get; } = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Gets the subscriptions to the controls that stay and to the registry.</summary>
    public MultipleDisposable Subscriptions { get; } = new();

    /// <summary>Gets the subscriptions to the rows, which are let go when the rows are rebuilt.</summary>
    public List<IDisposable> RowSubscriptions { get; } = [];

    /// <summary>Gets or sets the id of the action whose keys are being recorded, or empty.</summary>
    public string RecordingId
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets or sets the id of the action that waits for an answer about a conflict, or empty.</summary>
    public string ConflictId
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            field = value;
        }
    } = string.Empty;

    /// <summary>Gets or sets the chord that waits for an answer about a conflict.</summary>
    public KeyChord ConflictChord { get; set; }

    /// <summary>Stops following the registry and the controls.</summary>
    public void Dispose()
    {
        Subscriptions.Dispose();
        ForgetRows();
    }

    /// <summary>Stops following the controls of the rows.</summary>
    public void ForgetRows()
    {
        foreach (var subscription in RowSubscriptions)
        {
            subscription.Dispose();
        }

        RowSubscriptions.Clear();
    }
}
