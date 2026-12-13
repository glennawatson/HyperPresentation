// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A list of text rows of which one can be chosen. Only the rows in view are measured and drawn, so a list of a hundred
/// thousand items costs a frame no more than a list of ten.
/// </summary>
[GeneratedElement(ElementShape.Plain)]
[DebuggerDisplay("ListView {Name}: {Items.Count} items")]
public sealed partial class ListView : ITextRows
{
    /// <summary>The rows a list shows when no height is asked for.</summary>
    private const int DefaultRows = 8;

    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each row the user opens with Enter.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>Signals the checked rows each time the user changes them.</summary>
    private readonly Signal<IReadOnlyList<int>> _checkedChanged = new();

    /// <summary>The items.</summary>
    private IReadOnlyList<string> _items = [];

    /// <summary>The chosen row.</summary>
    private int _selectedIndex = -1;

    /// <summary>Gets or sets the items.</summary>
    [DisplayText]
    public IReadOnlyList<string> Items
    {
        get => _items;
        set
        {
            if (SetLayout(ref _items, value ?? []))
            {
                _selectedIndex = Math.Min(_selectedIndex, _items.Count - 1);
            }
        }
    }

    /// <summary>Gets or sets the chosen row, or -1 for none. Setting it from code signals nothing and scrolls nothing.</summary>
    [UserChanges(nameof(SelectionChanged))]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set => SetPaint(ref _selectedIndex, Math.Clamp(value, -1, _items.Count - 1));
    }

    /// <summary>Gets or sets the rows shown when the list is measured.</summary>
    public int VisibleRows
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultRows;

    /// <summary>
    /// Gets or sets a value indicating whether each row has a check box, so several can be chosen: a click or Space turns the row's
    /// check over. The current row is still <see cref="SelectedIndex"/>.
    /// </summary>
    public bool IsMultiSelect
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets the checked rows, in order. Setting them from code signals nothing.</summary>
    [UserChanges(nameof(CheckedChanged))]
    public IReadOnlyList<int> CheckedIndices
    {
        get
        {
            var rows = new int[CheckedRows.Count];
            CheckedRows.CopyTo(rows);
            Array.Sort(rows);
            return rows;
        }

        set
        {
            CheckedRows.Clear();
            foreach (var row in value ?? [])
            {
                _ = row >= 0 && row < _items.Count && CheckedRows.Add(row);
            }

            Invalidate(false);
        }
    }

    /// <summary>Gets the choices the user makes, with the chosen row.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Gets the checked rows each time the user checks or clears one.</summary>
    public IObservable<IReadOnlyList<int>> CheckedChanged => _checkedChanged;

    /// <summary>Gets the rows the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets the checked rows.</summary>
    public HashSet<int> CheckedRows { get; } = [];

    /// <summary>Gets how far the rows are scrolled up, in device pixels.</summary>
    public double Scroll { get; internal set; }

    /// <summary>Gets the row under the pointer, or -1.</summary>
    public int HoverRow { get; internal set; } = -1;

    /// <summary>Chooses a row as the user would, signalling the choice.</summary>
    /// <param name="index">The row.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= _items.Count || !SetPaint(ref _selectedIndex, index))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Turns a row's check over as the user would, and signals the checked rows.</summary>
    /// <param name="row">The row.</param>
    public void Toggle(int row)
    {
        if (!IsEnabled || !IsMultiSelect || row < 0 || row >= _items.Count)
        {
            return;
        }

        _ = CheckedRows.Remove(row) || CheckedRows.Add(row);
        Invalidate(false);
        _checkedChanged.OnNext(CheckedIndices);
    }

    /// <summary>Opens the chosen row as the user would with Enter.</summary>
    public void Activate()
    {
        if (!IsEnabled || _selectedIndex < 0)
        {
            return;
        }

        _activated.OnNext(_selectedIndex);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _activated.OnCompleted();
        _activated.Dispose();
        _checkedChanged.OnCompleted();
        _checkedChanged.Dispose();
    }
}
