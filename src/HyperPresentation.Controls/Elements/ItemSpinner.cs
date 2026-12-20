// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// One choice from a short ordered list, stepped through with up and down arrows, such as a size or a day of the week. It
/// takes the room of a number box and suits a list whose order matters more than seeing every choice at once.
/// </summary>
[DebuggerDisplay("ItemSpinner {Name}: {SelectedIndex} of {Items.Count}")]
public sealed partial class ItemSpinner : IGenerated
{
    /// <summary>The characters a spinner is wide unless told otherwise.</summary>
    private const int DefaultColumns = 12;

    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>The chosen item, or -1 for none.</summary>
    private int _selectedIndex = -1;

    /// <summary>Gets or sets the choices, in order.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Items
    {
        get;
        set
        {
            if (SetLayout(ref field, value ?? []))
            {
                _ = SetValue(ref _selectedIndex, Math.Min(_selectedIndex, field.Count - 1), nameof(SelectedIndex));
            }
        }
    } = [];

    /// <summary>Gets or sets the chosen item, or -1 for none. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetPaint(ref _selectedIndex, Math.Clamp(value, -1, Items.Count - 1));
    }

    /// <summary>Gets or sets a value indicating whether stepping past either end goes round to the other.</summary>
    public bool IsWrapping
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets how many characters wide the spinner is.</summary>
    [Range(1, int.MaxValue)]
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets the label read to screen readers.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the chosen item's text, or an empty string for none.</summary>
    public string SelectedItem => _selectedIndex >= 0 ? Items[_selectedIndex] : string.Empty;

    /// <summary>Gets the choices the user makes.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Steps through the choices as the user would, and signals when the choice changed.</summary>
    /// <param name="steps">How many choices to move: positive goes down the list.</param>
    public void Step(int steps)
    {
        var count = Items.Count;
        if (count == 0)
        {
            return;
        }

        var from = Math.Max(_selectedIndex, 0);
        Choose(IsWrapping ? (((from + steps) % count) + count) % count : from + steps);
    }

    /// <summary>Chooses an item as the user would, and signals when the choice changed.</summary>
    /// <param name="index">The item, kept within the list.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || Items.Count == 0 || !SetPaint(ref _selectedIndex, Math.Clamp(index, 0, Items.Count - 1), nameof(SelectedIndex)))
        {
            return;
        }

        _selectionChanged.OnNext(_selectedIndex);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _selectionChanged.CompleteAndDispose();
}
