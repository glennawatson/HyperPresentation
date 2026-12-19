// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>A tree view's rows built from a tree of items, with the item each row shows and the item to keep selected.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemTree: {Count} items")]
public sealed class ItemTree<TItem> : IDisposable
{
    /// <summary>The tree view.</summary>
    private readonly ITreeRows _tree;

    /// <summary>Gives an item's text.</summary>
    private readonly Func<TItem, string?> _text;

    /// <summary>Gives the items under an item.</summary>
    private readonly Func<TItem, IEnumerable<TItem?>?> _children;

    /// <summary>The item each row shows, by the row's node; nodes are told apart by reference, as the tree view does.</summary>
    private readonly Dictionary<TreeNode, TItem> _items = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The row of each item, the first where an item shows more than once.</summary>
    private readonly Dictionary<object, TreeNode> _nodes = [];

    /// <summary>The row above each row that is not at the top.</summary>
    private readonly Dictionary<TreeNode, TreeNode> _parents = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Keeps the open rows in step with the items, or <see langword="null"/>.</summary>
    private ItemExpansion<TItem>? _expansion;

    /// <summary>The item to keep selected.</summary>
    private TItem? _selected;

    /// <summary>Initializes a new instance of the <see cref="ItemTree{TItem}"/> class.</summary>
    /// <param name="tree">The tree rows, such as a tree view.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="children">Gives the items under an item, or <see langword="null"/> for none.</param>
    public ItemTree(ITreeRows tree, Func<TItem, string?> text, Func<TItem, IEnumerable<TItem?>?> children)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(children);
        _tree = tree;
        _text = text;
        _children = children;
    }

    /// <summary>Gets the number of rows.</summary>
    public int Count => _items.Count;

    /// <summary>Gets or sets the subscription to the binding that gives the items, ended with the tree.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Gets the item a row shows.</summary>
    /// <param name="node">The row, or <see langword="null"/>.</param>
    /// <returns>The item, or the default when the row is not one of this tree's.</returns>
    public TItem? ItemOf(TreeNode? node) => node is not null && _items.TryGetValue(node, out var item) ? item : default;

    /// <summary>Gets the row that shows an item.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    /// <returns>The row, or <see langword="null"/> when no row shows it.</returns>
    public TreeNode? NodeOf(TItem? item) => item is not null && _nodes.TryGetValue(item, out var node) ? node : null;

    /// <summary>Keeps the tree view's current row on the items a binding gives.</summary>
    /// <param name="selected">The items to select, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure of the binding.</param>
    /// <returns>The subscription.</returns>
    public IDisposable FollowSelection(IObservable<TItem?> selected, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(selected);
        ArgumentNullException.ThrowIfNull(onError);
        return selected.SubscribeSafe(Select, onError);
    }

    /// <summary>
    /// Opens the rows of the items a member says are open, follows the member when the items report its changes, and writes it back when
    /// the user opens or closes a row.
    /// </summary>
    /// <param name="rows">The element that shows the rows.</param>
    /// <param name="propertyName">The member's name, as an item reports its changes.</param>
    /// <param name="read">Reads whether an item is open.</param>
    /// <param name="write">Writes whether an item is open, or <see langword="null"/> when the member cannot be written.</param>
    /// <param name="onError">Takes a failure of writing an item.</param>
    /// <returns>The subscription; the rows stay as they are once it is disposed.</returns>
    public IDisposable FollowExpansion(IExpandableRows rows, string propertyName, Func<TItem, bool> read, Action<TItem, bool>? write, Action<Exception> onError)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(onError);
        _expansion?.Dispose();
        _expansion = new(this, rows, propertyName, read, write, onError);
        _expansion.Apply(_items);
        return _expansion;
    }

    /// <summary>
    /// Makes an item's row the current one and opens the rows above it, so it shows. Clears the current row when no row shows the item.
    /// </summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    public void Select(TItem? item)
    {
        _selected = item;
        var node = NodeOf(item);
        if (_tree is IExpandableRows rows)
        {
            for (var above = node is null ? null : _parents.GetValueOrDefault(node); above is not null; above = _parents.GetValueOrDefault(above))
            {
                rows.Expand(above, true);
            }
        }

        _tree.SelectedNode = node;
    }

    /// <summary>Replaces every row with the rows of a new tree of items, keeping the selected item's row current.</summary>
    /// <param name="roots">The items at the top, or <see langword="null"/> for none.</param>
    public void Reset(IEnumerable<TItem?>? roots)
    {
        _items.Clear();
        _nodes.Clear();
        _parents.Clear();
        _tree.Roots = Build(roots, [with(ReferenceEqualityComparer.Instance)]);
        _expansion?.Apply(_items);

        // The rows the user closed stay closed: only a new choice opens the rows above it.
        _tree.SelectedNode = NodeOf(_selected);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        _expansion?.Dispose();
        _expansion = null;
        _items.Clear();
        _nodes.Clear();
        _parents.Clear();
        _tree.Roots = [];
    }

    /// <summary>Builds the rows of a level of items, each registered before the rows under it so an item's first row is its outermost.</summary>
    /// <param name="items">The items, or <see langword="null"/>; null items are left out.</param>
    /// <param name="path">The items above this level; an item that holds itself is shown once more, without its children again.</param>
    /// <returns>The rows.</returns>
    private List<TreeNode> Build(IEnumerable<TItem?>? items, HashSet<object> path)
    {
        var nodes = new List<TreeNode>();
        foreach (var item in items ?? [])
        {
            if (item is null)
            {
                continue;
            }

            var children = new List<TreeNode>();
            var node = new TreeNode(_text(item) ?? string.Empty, children);
            _items[node] = item;
            _ = _nodes.TryAdd(item, node);
            nodes.Add(node);
            if (!path.Add(item))
            {
                continue;
            }

            children.AddRange(Build(_children(item), path));
            foreach (var child in children)
            {
                _parents[child] = node;
            }

            _ = path.Remove(item);
        }

        return nodes;
    }
}
