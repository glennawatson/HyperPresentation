// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Nested items that open and close, such as folders or chapters. The arrows move through the shown items, Right opens one or
/// steps into it, Left closes one or steps out to its parent, and Enter opens the item as the app sees fit.
/// </summary>
[DebuggerDisplay("TreeView {Name}: {Roots.Count} roots")]
public sealed partial class TreeView : IKeyboardElement, IExpandableRows, IGenerated, IRowView, IAccessibleParts
{
    /// <summary>Signals each item the user makes current.</summary>
    private readonly Signal<TreeNode> _selectionChanged = new();

    /// <summary>Signals each item the user opens with Enter.</summary>
    private readonly Signal<TreeNode> _activated = new();

    /// <summary>Signals each item that opens or closes.</summary>
    private readonly Signal<TreeNode> _expandedChanged = new();

    /// <summary>The open items, by reference.</summary>
    private readonly HashSet<TreeNode> _expanded = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The shown rows, in order.</summary>
    private readonly List<TreeRow> _rows = [];

    /// <summary>Whether the shown rows must be found again.</summary>
    private bool _rowsChanged = true;

    /// <summary>The row the current item was last found on, which is checked before the rows are searched.</summary>
    private int _knownRow = -1;

    /// <summary>Gets or sets the items at the top of the tree.</summary>
    public IReadOnlyList<TreeNode> Roots
    {
        get;
        set
        {
            if (SetLayout(ref field, value ?? []))
            {
                _rowsChanged = true;
            }
        }
    } = [];

    /// <summary>Gets or sets the current item, or <see langword="null"/>. Setting it from code signals nothing.</summary>
    public TreeNode? SelectedNode
    {
        get;
        set => RowViewState.SelectionMoved |= SetPaint(ref field, value);
    }

    /// <summary>Gets the items the user makes current.</summary>
    public IObservable<TreeNode> SelectedNodeChanged => _selectionChanged;

    /// <summary>Gets the items the user opens with Enter.</summary>
    public IObservable<TreeNode> Activated => _activated;

    /// <summary>Gets the items that open and close, by the user or from code.</summary>
    public IObservable<TreeNode> ExpandedChanged => _expandedChanged;

    /// <inheritdoc/>
    public int RowCount => Rows.Count;

    /// <inheritdoc/>
    public int CurrentRow
    {
        get
        {
            if (SelectedNode is not { } node)
            {
                return -1;
            }

            var rows = Rows;
            if (_knownRow >= 0 && _knownRow < rows.Count && ReferenceEquals(rows[_knownRow].Node, node))
            {
                return _knownRow;
            }

            _knownRow = RowOf(node);
            return _knownRow;
        }
    }

    /// <summary>Gets the shown rows: the roots, and the items under each open item.</summary>
    public List<TreeRow> Rows
    {
        get
        {
            if (_rowsChanged)
            {
                _rowsChanged = false;
                _rows.Clear();
                AddRows(Roots, 0, -1);
            }

            return _rows;
        }
    }

    /// <summary>Gets whether an item is open.</summary>
    /// <param name="node">The item.</param>
    /// <returns><see langword="true"/> when its children show.</returns>
    public bool IsExpanded(TreeNode node) => node is not null && _expanded.Contains(node);

    /// <summary>Opens or closes an item.</summary>
    /// <param name="node">The item.</param>
    /// <param name="expanded">Whether to open it.</param>
    public void Expand(TreeNode node, bool expanded)
    {
        ArgumentNullException.ThrowIfNull(node);
        var changed = expanded ? node.Children.Count > 0 && _expanded.Add(node) : _expanded.Remove(node);
        if (!changed)
        {
            return;
        }

        _rowsChanged = true;
        Invalidate(false);
        _expandedChanged.OnNext(node);
    }

    /// <summary>Makes an item current as the user would, and signals.</summary>
    /// <param name="node">The item.</param>
    public void Choose(TreeNode node)
    {
        if (!IsEnabled || node is null || ReferenceEquals(node, SelectedNode))
        {
            return;
        }

        // The user chose a row they can see, so the rows stay where they are.
        var moved = RowViewState.SelectionMoved;
        SelectedNode = node;
        RowViewState.SelectionMoved = moved;
        _selectionChanged.OnNext(node);
    }

    /// <summary>Opens the current item as the user would with Enter, and signals.</summary>
    public void Activate()
    {
        if (!IsEnabled || SelectedNode is not { } node)
        {
            return;
        }

        _activated.OnNext(node);
    }

    /// <inheritdoc/>
    public void ChooseRow(int row)
    {
        var rows = Rows;
        if (row < 0 || row >= rows.Count)
        {
            return;
        }

        _knownRow = row;
        Choose(rows[row].Node);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ActivateRow() => Activate();

    /// <summary>Finds the shown row of an item.</summary>
    /// <param name="node">The item.</param>
    /// <returns>The row, or -1 when it is inside a closed item.</returns>
    public int RowOf(TreeNode node)
    {
        var rows = Rows;
        for (var i = 0; i < rows.Count; i++)
        {
            if (ReferenceEquals(rows[i].Node, node))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    int IAccessibleParts.PartCount => Rows.Count;

    /// <inheritdoc/>
    AccessibleRole IAccessibleParts.PartRole => AccessibleRole.TreeItem;

    /// <inheritdoc/>
    int IAccessibleParts.FocusedPart => CurrentRow;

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
    bool IAccessibleParts.ExpandPart(int index, bool expanded)
    {
        if (!IsEnabled || index < 0 || index >= Rows.Count || Rows[index].Node.Children.Count == 0)
        {
            return false;
        }

        Expand(Rows[index].Node, expanded);
        return true;
    }

    /// <inheritdoc/>
    bool IAccessibleParts.FocusPart(int index)
    {
        if (index < 0 || index >= Rows.Count)
        {
            return false;
        }

        ChooseRow(index);
        return true;
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _selectionChanged.OnCompleted();
        _selectionChanged.Dispose();
        _activated.OnCompleted();
        _activated.Dispose();
        _expandedChanged.OnCompleted();
        _expandedChanged.Dispose();
    }

    /// <summary>Adds the rows of some items and, under each open one, its children's rows.</summary>
    /// <param name="nodes">The items.</param>
    /// <param name="depth">How deep they are.</param>
    /// <param name="parent">The row of the item they are under, or -1.</param>
    private void AddRows(IReadOnlyList<TreeNode> nodes, int depth, int parent)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            var row = _rows.Count;
            _rows.Add(new(node, depth, parent));
            if (node.Children.Count > 0 && _expanded.Contains(node))
            {
                AddRows(node.Children, depth + 1, row);
            }
        }
    }
}
