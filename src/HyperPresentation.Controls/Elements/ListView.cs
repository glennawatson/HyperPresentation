// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A list of text rows of which one can be chosen. Only the rows in view are measured and drawn, so a list of a hundred
/// thousand items costs a frame no more than a list of ten.
/// </summary>
[DebuggerDisplay("ListView {Name}: {Items.Count} items")]
public sealed partial class ListView : IActivatableRows, IAccessibleParts, IGenerated, IEndRows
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

    /// <summary>The choice the app made before there was anything to choose, or -1.</summary>
    private int _asked = -1;

    /// <summary>Gets or sets the items.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Items
    {
        get => _items;
        set
        {
            if (!SetLayout(ref _items, value ?? []))
            {
                return;
            }

            _ = SetValue(ref _selectedIndex, Math.Min(_selectedIndex, _items.Count - 1), nameof(SelectedIndex));
            if (_asked >= 0 && _items.Count > 0)
            {
                SelectedIndex = _asked;
            }

            ForgetCheckedBeyondItems();
        }
    }

    /// <summary>
    /// Gets or sets the chosen row, or -1 for none. Setting it from code signals nothing, and scrolls the list to the row unless
    /// <see cref="FollowsSelection"/> is off. One set before there are items is taken once they arrive.
    /// </summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            _asked = _items.Count == 0 ? value : -1;
            SelectionMoved |= SetPaint(ref _selectedIndex, Math.Clamp(value, -1, _items.Count - 1));
        }
    }

    /// <summary>Gets or sets the rows shown when the list is measured.</summary>
    [Range(1, int.MaxValue)]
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
            if (CheckedRows.SetEquals(value ?? []))
            {
                return;
            }

            CheckedRows.Clear();
            foreach (var row in value ?? [])
            {
                _ = row >= 0 && row < _items.Count && CheckedRows.Add(row);
            }

            Invalidate(false);
            ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        }
    }

    /// <summary>Gets or sets when the scroll bar shows: when the rows overflow, always, or never.</summary>
    public ScrollBarVisibility BarVisibility
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets how far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ScrollStep
    {
        get;
        set => SetValue(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>Gets or sets the shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ThumbSize
    {
        get;
        set => SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the list scrolls to show a selection the app sets, as it does unless turned off. A list
    /// the user scrolls stays where it is until the selection moves again.
    /// </summary>
    [System.ComponentModel.DefaultValue(true)]
    public bool FollowsSelection
    {
        get;
        set => SetValue(ref field, value);
    } = true;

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

    /// <summary>Gets the choices the user makes, with the chosen row.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the checked rows each time the user checks or clears one.</summary>
    public IObservable<IReadOnlyList<int>> CheckedIndicesChanged => _checkedChanged;

    /// <summary>Gets the rows the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets how far the rows are scrolled up, in device pixels.</summary>
    public double Scroll
    {
        get;
        internal set => SetValue(ref field, value);
    }

    /// <summary>Gets the row under the pointer, or -1.</summary>
    public int HoverRow { get; internal set; } = -1;

    /// <summary>Gets the checked rows.</summary>
    public HashSet<int> CheckedRows { get; } = [];

    /// <summary>Gets or sets a value indicating whether the app moved the selection since the list was last drawn.</summary>
    internal bool SelectionMoved { get; set; }

    /// <summary>Chooses a row as the user would, signalling the choice.</summary>
    /// <param name="index">The row.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= _items.Count || !SetPaint(ref _selectedIndex, index, nameof(SelectedIndex)))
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
        ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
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

    /// <summary>Drops the checks of rows that a shorter list no longer has.</summary>
    private void ForgetCheckedBeyondItems()
    {
        if (CheckedRows.Count == 0)
        {
            return;
        }

        if (CheckedRows.RemoveWhere(row => row >= _items.Count) > 0)
        {
            ElementState.RaisePropertyChanged(this, nameof(CheckedIndices));
        }
    }

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => _items.Count;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.ListItem;

    /// <inheritdoc/>
    int IAccessibleParts.FocusedPart => _selectedIndex;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    AccessiblePart IAccessibleParts.DescribePart(ControlLook look, int index) => RowParts.Describe(look, this, index);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    int IAccessibleParts.PartAt(ControlLook look, double x, double y) => RowParts.At(look, this, x, y);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    bool IAccessibleParts.ChoosePart(ElementHost host, int index) => RowParts.Choose(host, this, index);

    /// <inheritdoc/>
    bool IAccessibleParts.FocusPart(int index)
    {
        if (index < 0 || index >= _items.Count)
        {
            return false;
        }

        Choose(index);
        return true;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        EndWatch.Dispose();
        _selectionChanged.CompleteAndDispose();
        _activated.CompleteAndDispose();
        _checkedChanged.CompleteAndDispose();
    }
}
