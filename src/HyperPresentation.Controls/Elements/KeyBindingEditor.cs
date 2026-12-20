// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.KeyBindings;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Lets a person see and change the keys of every action in a <see cref="KeyBindingRegistry"/>. It is built from ordinary controls, so it
/// follows the window's palette, high contrast theme and text size, and every part has a screen reader name and works from the keyboard.
/// Actions are grouped under collapsible category headings the host chose, and each shows its keys, its default and what it does. A
/// person can search by name or by pressing the keys they remember, choose Change and press new keys (Escape cancels, Backspace removes the
/// key), reset one action or all of them, and undo the last change. When keys belong to another action the editor says so in words and offers
/// one button to take them. Nothing changes without a press, and nothing disappears on a timer.
/// </summary>
[DebuggerDisplay("KeyBindingEditor {Name}")]
public sealed partial class KeyBindingEditor : IGenerated, IComposedControl
{
    /// <summary>What the editor keeps while it shows a registry, or <see langword="null"/> when it shows none.</summary>
    private KeyBindingEditorState? _state;

    /// <summary>
    /// Gets or sets the registry whose actions the editor shows and changes, or <see langword="null"/> to show nothing. Setting it builds
    /// the editor's controls, and the editor then follows the registry's changes, including ones made on another thread.
    /// </summary>
    public KeyBindingRegistry? Registry
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            Show(value);
            ElementState.RaisePropertyChanged(this, nameof(Registry));
        }
    }

    /// <summary>Stops following the registry once the editor is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _state?.Dispose();

    /// <summary>Takes down the controls of the registry shown before and builds those of a new one.</summary>
    /// <param name="registry">The registry, or <see langword="null"/> for none.</param>
    private void Show(KeyBindingRegistry? registry)
    {
        _state?.Dispose();
        _state = null;
        KeyBindingEditorBuilder.Clear(this);
        if (registry is null)
        {
            return;
        }

        var state = new KeyBindingEditorState(this, registry, KeyBindingEditorBuilder.BuildParts(this), ContextSequencer.Current);
        KeyBindingEditorActions.Wire(state);
        KeyBindingEditorBuilder.BuildRows(state);
        KeyBindingEditorView.Refresh(state);
        _state = state;
    }
}
