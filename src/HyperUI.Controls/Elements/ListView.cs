// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperUI.Controls.Declarative;
using ReactiveUI.Primitives.Signals;

namespace HyperUI.Controls.Elements;

/// <summary>
/// A list of text rows of which one can be chosen. Only the rows in view are measured and drawn, so a list of a hundred
/// thousand items costs a frame no more than a list of ten.
/// </summary>
[DebuggerDisplay("ListView {Name}: {Items.Count} items")]
public sealed class ListView : Element
{
    /// <summary>The rows a list shows when no height is asked for.</summary>
    private const int DefaultRows = 8;

    /// <summary>Signals each choice the user makes.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each row the user opens with Enter.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>The items.</summary>
    private IReadOnlyList<string> _items = [];

    /// <summary>The chosen row.</summary>
    private int _selectedIndex = -1;

    /// <summary>Gets or sets the items.</summary>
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

    /// <summary>Gets the choices the user makes, with the chosen row.</summary>
    public IObservable<int> SelectionChanged => _selectionChanged;

    /// <summary>Gets the rows the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets or sets how far the rows are scrolled up, in device pixels.</summary>
    internal double Scroll { get; set; }

    /// <summary>Gets or sets the row under the pointer, or -1.</summary>
    internal int HoverRow { get; set; } = -1;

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

    /// <summary>Opens the chosen row as the user would with Enter.</summary>
    public void Activate()
    {
        if (!IsEnabled || _selectedIndex < 0)
        {
            return;
        }

        _activated.OnNext(_selectedIndex);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _activated.OnCompleted();
        _activated.Dispose();
    }
}
