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
/// Rows of text under column headings. Columns are as wide as their text needs, sampled from the first rows, and the last takes the
/// room left. Clicking a heading asks for that order through <see cref="Sorted"/>; the app sorts its rows and gives them back,
/// so the table never holds a second copy of the data.
/// </summary>
[DebuggerDisplay("Table {Name}: {Columns.Count} columns, {Rows.Count} rows")]
public sealed partial class Table : IKeyboardElement, IGenerated, IRowView, IAccessibleParts, ICellRows, IEndRows
{
    /// <summary>Signals each row the user makes current.</summary>
    private readonly Signal<int> _selectionChanged = new();

    /// <summary>Signals each row the user opens with Enter.</summary>
    private readonly Signal<int> _activated = new();

    /// <summary>Signals each order the user asks for.</summary>
    private readonly Signal<TableSort> _sorted = new();

    /// <summary>The current row.</summary>
    private int _selectedIndex = -1;

    /// <summary>The choice the app made before there was anything to choose, or -1.</summary>
    private int _asked = -1;

    /// <summary>Gets or sets the column headings.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Columns
    {
        get;
        set => SetLayout(ref field, value ?? []);
    } = [];

    /// <summary>Gets or sets the rows, each a list of its cells' text in column order.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows
    {
        get;
        set
        {
            if (!SetLayout(ref field, value ?? []))
            {
                return;
            }

            _ = SetValue(ref _selectedIndex, Math.Min(_selectedIndex, field.Count - 1), nameof(SelectedIndex));
            if (_asked >= 0 && field.Count > 0)
            {
                SelectedIndex = _asked;
            }
        }
    } = [];

    /// <summary>Gets or sets the current row, or -1. Setting it from code signals nothing. One set before there are rows is taken once they arrive.</summary>
    [Range(-1, int.MaxValue)]
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            _asked = Rows.Count == 0 ? value : -1;
            RowViewState.SelectionMoved |= SetPaint(ref _selectedIndex, Math.Clamp(value, -1, Rows.Count - 1));
        }
    }

    /// <summary>Gets or sets the column the rows are ordered by, shown with an arrow on its heading, or -1.</summary>
    [Range(-1, int.MaxValue)]
    public int SortColumn
    {
        get;
        set => SetPaint(ref field, Math.Max(-1, value));
    } = -1;

    /// <summary>Gets or sets a value indicating whether the order runs from the largest down.</summary>
    public bool SortDescending
    {
        get;
        set => SetPaint(ref field, value);
    }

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

    /// <summary>Gets the rows the user makes current.</summary>
    public IObservable<int> SelectedIndexChanged => _selectionChanged;

    /// <summary>Gets the rows the user opens with Enter.</summary>
    public IObservable<int> Activated => _activated;

    /// <summary>Gets the orders the user asks for by clicking a heading: the same heading again turns the order round.</summary>
    public IObservable<TableSort> Sorted => _sorted;

    /// <inheritdoc/>
    public int RowCount => Rows.Count;

    /// <inheritdoc/>
    public int CurrentRow => _selectedIndex;

    /// <summary>Gets each column's width across the table now.</summary>
    public List<double> Widths { get; } = [];

    /// <summary>Gets each column's width as its text needs.</summary>
    public List<double> Natural { get; } = [];

    /// <summary>Gets or sets the headings the natural widths were found for.</summary>
    [System.ComponentModel.Browsable(false)]
    public IReadOnlyList<string>? NaturalColumns { get; set; }

    /// <summary>Gets or sets the rows the natural widths were found for.</summary>
    [System.ComponentModel.Browsable(false)]
    public IReadOnlyList<IReadOnlyList<string>>? NaturalRows { get; set; }

    /// <summary>Gets or sets the width the column widths were fitted to, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public double FittedTo { get; set; } = -1;

    /// <summary>Gets or sets the heading under the pointer, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverColumn { get; set; } = -1;

    /// <summary>Gets or sets the column whose right edge is under the pointer, which a drag resizes, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverEdge { get; set; } = -1;

    /// <summary>Gets or sets the column being resized, or -1.</summary>
    [System.ComponentModel.Browsable(false)]
    public int Resizing { get; set; } = -1;

    /// <summary>Gets or sets where the resize started.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ResizeFrom { get; set; }

    /// <summary>Gets or sets the width of the column being resized when the drag started.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ResizeLeft { get; set; }

    /// <summary>Gets or sets the width of the column after it when the drag started.</summary>
    [System.ComponentModel.Browsable(false)]
    public double ResizeRight { get; set; }

    /// <summary>Gets or sets a value indicating whether the user has sized the columns, so a new width scales their sizes rather than fitting the text again.</summary>
    [System.ComponentModel.Browsable(false)]
    public bool UserSized { get; set; }

    /// <summary>Makes a row current as the user would, and signals.</summary>
    /// <param name="index">The row.</param>
    public void Choose(int index)
    {
        if (!IsEnabled || index < 0 || index >= Rows.Count || !SetPaint(ref _selectedIndex, index, nameof(SelectedIndex)))
        {
            return;
        }

        _selectionChanged.OnNext(index);
    }

    /// <summary>Opens the current row as the user would with Enter, and signals.</summary>
    public void Activate()
    {
        if (!IsEnabled || _selectedIndex < 0)
        {
            return;
        }

        _activated.OnNext(_selectedIndex);
    }

    /// <summary>Asks for the rows in a column's order as the user would by clicking its heading: the same column again turns the order round.</summary>
    /// <param name="column">The column.</param>
    public void SortBy(int column)
    {
        if (!IsEnabled || column < 0 || column >= Columns.Count)
        {
            return;
        }

        SortDescending = column == SortColumn && !SortDescending;
        SortColumn = column;
        _sorted.OnNext(new(column, SortDescending));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ChooseRow(int row) => Choose(row);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ActivateRow() => Activate();

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => Rows.Count;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.TableRow;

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
        if (index < 0 || index >= Rows.Count)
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
        _sorted.CompleteAndDispose();
    }
}
