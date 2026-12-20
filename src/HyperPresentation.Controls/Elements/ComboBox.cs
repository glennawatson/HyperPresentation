// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A choice of one item from a list that opens below the box.</summary>
[DebuggerDisplay("ComboBox {Name}: {SelectedText}")]
public sealed partial class ComboBox : ITextRows, IGenerated, IEndRows
{
    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>The items.</summary>
    private IReadOnlyList<string> _items = [];

    /// <summary>The chosen item.</summary>
    private int _selectedIndex = -1;

    /// <summary>Gets or sets the items.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Items
    {
        get => _items;
        set
        {
            if (SetLayout(ref _items, value ?? []))
            {
                _ = SetValue(ref _selectedIndex, Math.Min(_selectedIndex, _items.Count - 1), nameof(SelectedIndex));
            }
        }
    }

    /// <summary>Gets or sets the chosen item, or -1 for none. Setting it from code signals nothing.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetPaint(ref _selectedIndex, Math.Clamp(value, -1, _items.Count - 1));
    }

    /// <summary>Gets the chosen item's text, or empty.</summary>
    public string SelectedText => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : string.Empty;

    /// <summary>Gets or sets how many rows before the end <see cref="EndNeared"/> tells; 0 for as many as are in view.</summary>
    [Range(0, int.MaxValue)]
    public int LoadAheadRows
    {
        get;
        set => SetValue(ref field, Math.Max(0, value));
    }

    /// <summary>
    /// Gets a signal of how many items there are, each time the person nears the end of them, so that more can be added before they
    /// get there. It tells once until there are more items or the person moves away.
    /// </summary>
    public IObservable<int> EndNeared => EndWatch.Neared;

    /// <inheritdoc/>
    [System.ComponentModel.Browsable(false)]
    public EndWatch EndWatch { get; } = new();

    /// <summary>Gets the choices the user makes, with the chosen item.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Chooses an item as the user would and signals the choice.</summary>
    /// <param name="index">The item.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= _items.Count || !SetPaint(ref _selectedIndex, index, nameof(SelectedIndex)))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        EndWatch.Dispose();
        _selectionChanged.CompleteAndDispose();
    }
}
