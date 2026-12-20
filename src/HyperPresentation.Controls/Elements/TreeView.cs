// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Nested items that open and close, such as folders or chapters. The arrows move through the shown items, Right opens one or
/// steps into it, Left closes one or steps out to its parent, and Enter opens the item as the app sees fit.
/// </summary>
[DebuggerDisplay("TreeView {Name}: {Roots.Count} roots")]
public sealed partial class TreeView : IKeyboardElement, ILazyTreeRows, IGenerated, IRowView, IAccessibleParts, IEndRows
{
    /// <summary>Signals each item the user makes current.</summary>
    private readonly Signal<TreeNode> _selectionChanged = new();

    /// <summary>Signals each item the user opens with Enter.</summary>
    private readonly Signal<TreeNode> _activated = new();

    /// <summary>Signals each item that opens or closes.</summary>
    private readonly Signal<TreeNode> _expandedChanged = new();

    /// <summary>Signals each item that stands for items still to come, as it comes into view.</summary>
    private readonly Signal<TreeNode> _moreShown = new();

    /// <summary>The shown items that stand for items still to come.</summary>
    private readonly List<TreeNode> _more = [];

    /// <summary>Those of them that came into view since they were last told of.</summary>
    private readonly List<TreeNode> _shownMore = [];

    /// <summary>Those of them already told of, which are told of again only after they were gone for a while.</summary>
    private readonly HashSet<TreeNode> _told = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The open items, by reference.</summary>
    private readonly HashSet<TreeNode> _expanded = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The shown rows, in order.</summary>
    private readonly List<TreeRow> _rows = [];

    /// <summary>Whether the shown rows must be found again.</summary>
    private bool _rowsChanged = true;

    /// <summary>The row the current item was last found on, which is checked before the rows are searched.</summary>
    private int _knownRow = -1;

    /// <summary>Initializes a new instance of the <see cref="TreeView"/> class.</summary>
    public TreeView() => _ = MoreWatch.Neared.SubscribeSafe(_ => TellMore(), _moreShown.OnError);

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

    /// <summary>Gets or sets how many rows before the end <see cref="EndNeared"/> tells; 0 for as many as are in view.</summary>
    [Range(0, int.MaxValue)]
    public int LoadAheadRows
    {
        get;
        set => field = Math.Max(0, value);
    }

    /// <summary>
    /// Gets a signal of how many items there are, each time the person nears the end of them, so that more can be added before they
    /// get there. It tells once until there are more items or the person moves away.
    /// </summary>
    public IObservable<int> EndNeared => EndWatch.Neared;

    /// <inheritdoc/>
    [System.ComponentModel.Browsable(false)]
    public EndWatch EndWatch { get; } = new();

    /// <inheritdoc/>
    public IObservable<TreeNode> MoreShown => _moreShown;

    /// <summary>Gets or sets the words of a row that stands for items still to come.</summary>
    [System.ComponentModel.Localizable(true)]
    public string LoadingText
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = "Loading…";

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
                _more.Clear();
                AddRows(Roots, 0, -1);
                _ = _told.RemoveWhere(node => !_more.Contains(node));
            }

            return _rows;
        }
    }

    /// <summary>Gets what tells of the noted rows once the frame is drawn.</summary>
    internal EndWatch MoreWatch { get; } = new();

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
        var changed = expanded ? node.CanOpen && _expanded.Add(node) : _expanded.Remove(node);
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
        if (!IsEnabled || node is null or { IsMore: true } || ReferenceEquals(node, SelectedNode))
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

    /// <inheritdoc/>
    public void ReadAgain()
    {
        _rowsChanged = true;
        Invalidate(true);
    }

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
        if (!IsEnabled || index < 0 || index >= Rows.Count || !Rows[index].Node.CanOpen)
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

    /// <summary>Notes the rows that stand for items still to come among those in view or about to be, each once.</summary>
    /// <param name="first">The first row in view.</param>
    /// <param name="last">The last row about to be in view.</param>
    /// <returns><see langword="true"/> when there is one to tell about.</returns>
    internal bool NotesMore(int first, int last)
    {
        var rows = Rows;
        if (_more.Count == 0)
        {
            return false;
        }

        for (var i = Math.Max(0, first); i <= last && i < rows.Count; i++)
        {
            var node = rows[i].Node;
            if (!node.IsMore || !_told.Add(node))
            {
                continue;
            }

            _shownMore.Add(node);
        }

        return _shownMore.Count > 0;
    }

    /// <summary>Tells of the noted rows, now that the frame is drawn.</summary>
    private void TellMore()
    {
        TreeNode[] shown = [.. _shownMore];
        _shownMore.Clear();
        for (var i = 0; i < shown.Length; i++)
        {
            _moreShown.OnNext(shown[i]);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        EndWatch.Dispose();
        MoreWatch.Dispose();
        _moreShown.OnCompleted();
        _moreShown.Dispose();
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
            if (node.IsMore)
            {
                _more.Add(node);
            }

            if (node.Children.Count > 0 && _expanded.Contains(node))
            {
                AddRows(node.Children, depth + 1, row);
            }
        }
    }
}
