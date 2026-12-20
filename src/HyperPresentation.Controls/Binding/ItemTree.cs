// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>
/// The rows of a tree view built from a collection of items and the items under each, with the item to keep selected. The items under
/// an item are read when the person opens it, and every collection read is followed as it changes.
/// </summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemTree: {Count} items")]
public sealed class ItemTree<TItem> : IDisposable
{
    /// <summary>The tree rows.</summary>
    private readonly ITreeRows _tree;

    /// <summary>The tree rows when they take children as they are opened, or <see langword="null"/> to read every item at once.</summary>
    private readonly ILazyTreeRows? _lazy;

    /// <summary>Gives an item's text.</summary>
    private readonly Func<TItem, string?> _text;

    /// <summary>Gives the items under an item.</summary>
    private readonly Func<TItem, IEnumerable<TItem?>?> _children;

    /// <summary>Takes a failure to read items, or <see langword="null"/> to let it through.</summary>
    private readonly Action<Exception>? _onError;

    /// <summary>The item each row shows, by the row's node; nodes are told apart by reference, as the tree view does.</summary>
    private readonly Dictionary<TreeNode, TreeBranch<TItem>> _branches = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The row of each item, the first where an item shows more than once.</summary>
    private readonly Dictionary<object, TreeNode> _nodes = [];

    /// <summary>The items whose rest is still to come, by the node that stands for it.</summary>
    private readonly Dictionary<TreeNode, TreeLevel<TItem>> _waiting = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>Reads the items under a row as it opens, or <see langword="null"/>.</summary>
    private readonly IDisposable? _opening;

    /// <summary>Asks for the rest of some items as their end comes into view, or <see langword="null"/>.</summary>
    private readonly IDisposable? _nearing;

    /// <summary>The items at the top, or <see langword="null"/> before there are any.</summary>
    private TreeLevel<TItem>? _top;

    /// <summary>Keeps the open rows in step with the items, or <see langword="null"/>.</summary>
    private ItemExpansion<TItem>? _expansion;

    /// <summary>The item to keep selected.</summary>
    private TItem? _selected;

    /// <summary>Initializes a new instance of the <see cref="ItemTree{TItem}"/> class.</summary>
    /// <param name="tree">The tree rows, such as a tree view.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="children">Gives the items under an item, or <see langword="null"/> for none.</param>
    public ItemTree(ITreeRows tree, Func<TItem, string?> text, Func<TItem, IEnumerable<TItem?>?> children)
        : this(tree, text, children, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ItemTree{TItem}"/> class.</summary>
    /// <param name="tree">The tree rows, such as a tree view.</param>
    /// <param name="text">Gives an item's text.</param>
    /// <param name="children">Gives the items under an item, or <see langword="null"/> for none.</param>
    /// <param name="onError">Takes a failure to read items as a row opens, or <see langword="null"/> to let it through.</param>
    public ItemTree(ITreeRows tree, Func<TItem, string?> text, Func<TItem, IEnumerable<TItem?>?> children, Action<Exception>? onError)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(children);
        _tree = tree;
        _lazy = tree as ILazyTreeRows;
        _text = text;
        _children = children;
        _onError = onError;
        _opening = _lazy?.ExpandedChanged.SubscribeSafe(Open, Report);
        _nearing = _lazy?.MoreShown.SubscribeSafe(LoadMore, Report);
    }

    /// <summary>Gets the number of items read so far.</summary>
    public int Count => _branches.Count;

    /// <summary>Gets or sets the subscription to the binding that gives the items, ended with the tree.</summary>
    public IDisposable? Source { get; set; }

    /// <summary>Gets the item a row shows.</summary>
    /// <param name="node">The row, or <see langword="null"/>.</param>
    /// <returns>The item, or the default when the row is not one of this tree's.</returns>
    public TItem? ItemOf(TreeNode? node) => node is not null && _branches.TryGetValue(node, out var branch) ? branch.Item : default;

    /// <summary>Gets the row that shows an item that has been read.</summary>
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
        _expansion.Apply([.. _branches.Values]);
        return _expansion;
    }

    /// <summary>
    /// Makes an item's row the current one and opens the rows above it, so it shows. Clears the current row when no row shows the item.
    /// An item that has not been read is looked for under every item that gives its children at once.
    /// </summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    public void Select(TItem? item)
    {
        _selected = item;
        var node = Find(item);
        if (node is not null && _tree is IExpandableRows rows)
        {
            for (var above = _branches[node].Parent; above is not null; above = above.Parent)
            {
                rows.Expand(above.Node, true);
            }
        }

        _tree.SelectedNode = node;
    }

    /// <summary>Replaces every row with the rows of new items.</summary>
    /// <param name="roots">The items at the top, or <see langword="null"/>; null items are left out.</param>
    public void Reset(IEnumerable<TItem?>? roots)
    {
        Clear();
        var top = Follow(null, roots, []);
        _top = top;
        var read = Read(top);
        _tree.Roots = top.Nodes;
        _expansion?.Apply(read);

        // The rows the user closed stay closed: only a new choice opens the rows above it.
        _tree.SelectedNode = Find(_selected);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Source?.Dispose();
        Source = null;
        _opening?.Dispose();
        _nearing?.Dispose();
        _expansion?.Dispose();
        _expansion = null;
        _top?.Dispose();
        Clear();
        _tree.Roots = [];
    }

    /// <summary>Lets go of every item.</summary>
    private void Clear()
    {
        if (_top is { } top)
        {
            Drop(top);
        }

        _top = null;
        _branches.Clear();
        _nodes.Clear();
        _waiting.Clear();
    }

    /// <summary>Hands on a failure.</summary>
    /// <param name="error">The failure.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Report(Exception error) => _onError?.Invoke(error);

    /// <summary>Follows a collection of items without making their nodes yet.</summary>
    /// <param name="owner">The item they are under, or <see langword="null"/> for the roots.</param>
    /// <param name="items">The items, or <see langword="null"/>.</param>
    /// <param name="nodes">The list their nodes go in.</param>
    /// <returns>The items.</returns>
    private TreeLevel<TItem> Follow(TreeBranch<TItem>? owner, IEnumerable<TItem?>? items, TreeChildren nodes)
    {
        var level = new TreeLevel<TItem>(owner, ItemSources.Open(items, _onError), nodes);
        level.Follow(Change, ChangeMore);
        return level;
    }

    /// <summary>Makes the nodes of some items that have none.</summary>
    /// <param name="level">The items.</param>
    /// <returns>The branches made, including those under them when the tree takes everything at once.</returns>
    private List<TreeBranch<TItem>> Read(TreeLevel<TItem> level)
    {
        var made = new List<TreeBranch<TItem>>();
        level.IsRead = true;
        foreach (var item in level.Collection ?? [])
        {
            if (item is null)
            {
                level.HasGaps = true;
                continue;
            }

            Add(level, level.Nodes.Count, item, made);
        }

        ShowMore(level);
        if (level.Lazy is { Count: 0, HasMore: true } lazy)
        {
            lazy.LoadMore();
        }

        return made;
    }

    /// <summary>Makes the node of an item.</summary>
    /// <param name="level">The items it is among.</param>
    /// <param name="index">Its place among their nodes.</param>
    /// <param name="item">The item.</param>
    /// <param name="made">Takes the branches made.</param>
    private void Add(TreeLevel<TItem> level, int index, TItem item, List<TreeBranch<TItem>> made)
    {
        var children = new TreeChildren();
        var node = new TreeNode(_text(item) ?? string.Empty, children);
        var branch = new TreeBranch<TItem>(item, node, level);
        level.Nodes.Insert(index, node);
        _branches[node] = branch;
        _ = _nodes.TryAdd(item!, node);
        made.Add(branch);
        if (level.Owner?.IsWithin(item) == true)
        {
            return;
        }

        var under = Follow(branch, _children(item), children);
        branch.Under = under;
        if (_lazy is not null)
        {
            children.MayOpen = under.MayHaveItems();
            return;
        }

        made.AddRange(Read(under));
    }

    /// <summary>Makes the nodes under a row that opens for the first time.</summary>
    /// <param name="node">The row, opened or closed.</param>
    private void Open(TreeNode node)
    {
        if (_lazy?.IsExpanded(node) != true || !_branches.TryGetValue(node, out var branch) || branch.Under is not { IsRead: false } under)
        {
            return;
        }

        ReadUnder(under);
    }

    /// <summary>Makes the nodes under an item that has none yet.</summary>
    /// <param name="under">The items under it.</param>
    private void ReadUnder(TreeLevel<TItem> under)
    {
        var read = Read(under);
        under.Nodes.MayOpen = under.Nodes.Count > 0;
        _lazy?.ReadAgain();
        _expansion?.Apply(read);
    }

    /// <summary>Asks for the rest of the items a node stands for.</summary>
    /// <param name="more">The node.</param>
    private void LoadMore(TreeNode more)
    {
        if (!_waiting.TryGetValue(more, out var level))
        {
            return;
        }

        level.Lazy?.LoadMore();
    }

    /// <summary>
    /// Gets whether some items have more to come. Items on their way with no more to ask for, as from an observable, count too, so
    /// the person sees that some will come.
    /// </summary>
    /// <param name="level">The items.</param>
    /// <returns><see langword="true"/> when a node stands for the rest.</returns>
    private bool IsMoreToCome(TreeLevel<TItem> level) => _lazy is not null && level.Lazy is { } lazy && (lazy.HasMore || lazy.IsLoading);

    /// <summary>Puts a new node at the end of items whose rest is still to come, and takes it away once they are all here.</summary>
    /// <param name="level">The items.</param>
    private void ShowMore(TreeLevel<TItem> level)
    {
        if (level.More is { } old)
        {
            level.Nodes.RemoveAt(level.Nodes.Count - 1);
            _ = _waiting.Remove(old);
        }

        if (!IsMoreToCome(level))
        {
            return;
        }

        var more = new TreeNode(string.Empty) { IsMore = true };
        level.Nodes.Add(more);
        _waiting[more] = level;
    }

    /// <summary>Brings the node for items still to come in step with lazy items that say whether there are more.</summary>
    /// <param name="level">The items.</param>
    private void ChangeMore(TreeLevel<TItem> level)
    {
        if (!level.IsRead)
        {
            Show(level);
            return;
        }

        // A node that stays is not told of again, or items that cannot be read would be asked for with every frame.
        if (level.More is not null == IsMoreToCome(level))
        {
            return;
        }

        ShowMore(level);
        Show(level);
    }

    /// <summary>Brings the nodes of some items in step with a change of their collection.</summary>
    /// <param name="level">The items.</param>
    /// <param name="change">The change.</param>
    private void Change(TreeLevel<TItem> level, NotifyCollectionChangedEventArgs change)
    {
        if (!level.IsRead)
        {
            Show(level);
            return;
        }

        var made = new List<TreeBranch<TItem>>();
        if (change is { Action: NotifyCollectionChangedAction.Add, NewItems: { } added }
            && change.NewStartingIndex == level.ItemCount
            && !level.HasGaps
            && !added.Contains(null))
        {
            Append(level, added, made);
        }
        else
        {
            Renew(level, made);
        }

        ShowMore(level);
        Show(level);
        _expansion?.Apply(made);
        KeepSelection();
    }

    /// <summary>Makes the nodes of items added at the end.</summary>
    /// <param name="level">The items they join.</param>
    /// <param name="added">The items.</param>
    /// <param name="made">Takes the branches made.</param>
    private void Append(TreeLevel<TItem> level, IList added, List<TreeBranch<TItem>> made)
    {
        var at = level.ItemCount;
        for (var i = 0; i < added.Count; i++)
        {
            Add(level, at + i, (TItem)added[i]!, made);
        }
    }

    /// <summary>Puts the nodes of some items in their order now. An item that stays keeps its node, and so stays open.</summary>
    /// <param name="level">The items.</param>
    /// <param name="made">Takes the branches made for new items.</param>
    private void Renew(TreeLevel<TItem> level, List<TreeBranch<TItem>> made)
    {
        var before = NodesByItem(level);
        if (level.More is { } more)
        {
            _ = _waiting.Remove(more);
        }

        level.Nodes.Clear();
        level.HasGaps = false;
        foreach (var item in level.Collection ?? [])
        {
            if (item is null)
            {
                level.HasGaps = true;
            }
            else if (before.TryGetValue(item, out var same) && same.TryDequeue(out var node))
            {
                level.Nodes.Add(node);
            }
            else
            {
                Add(level, level.Nodes.Count, item, made);
            }
        }

        DropAll(before.Values);
    }

    /// <summary>Gets the nodes of some items by item, as an item may be there more than once.</summary>
    /// <param name="level">The items.</param>
    /// <returns>The nodes.</returns>
    private Dictionary<object, Queue<TreeNode>> NodesByItem(TreeLevel<TItem> level)
    {
        var nodes = new Dictionary<object, Queue<TreeNode>>();
        for (var i = 0; i < level.ItemCount; i++)
        {
            var node = level.Nodes[i];
            ref var same = ref CollectionsMarshal.GetValueRefOrAddDefault(nodes, _branches[node].Item!, out _);
            same ??= new();
            same.Enqueue(node);
        }

        return nodes;
    }

    /// <summary>Lets go of the items that are no longer there.</summary>
    /// <param name="gone">Their nodes.</param>
    private void DropAll(Dictionary<object, Queue<TreeNode>>.ValueCollection gone)
    {
        foreach (var nodes in gone)
        {
            while (nodes.TryDequeue(out var node))
            {
                Drop(node);
            }
        }
    }

    /// <summary>Has the tree show some items as they are now.</summary>
    /// <param name="level">The items.</param>
    private void Show(TreeLevel<TItem> level)
    {
        if (level.Owner is { } owner && _lazy is not null)
        {
            var couldOpen = level.Nodes.MayOpen;
            level.Nodes.MayOpen = level.IsRead ? level.Nodes.Count > 0 : level.MayHaveItems();
            if (!couldOpen && level.Nodes.MayOpen)
            {
                _expansion?.Apply([owner]);
            }
        }

        if (_lazy is { } lazy)
        {
            lazy.ReadAgain();
            return;
        }

        if (_top is not { } top)
        {
            return;
        }

        _tree.Roots = [.. top.Nodes];
    }

    /// <summary>Selects the item to keep selected again when the current row is gone, or when the item has just come.</summary>
    private void KeepSelection()
    {
        if (_tree.SelectedNode is { } current && _branches.ContainsKey(current))
        {
            return;
        }

        _tree.SelectedNode = NodeOf(_selected);
    }

    /// <summary>Lets go of an item and everything under it.</summary>
    /// <param name="node">The item's node.</param>
    private void Drop(TreeNode node)
    {
        if (!_branches.Remove(node, out var branch))
        {
            return;
        }

        _expansion?.Forget(node);
        if (_nodes.TryGetValue(branch.Item!, out var first) && ReferenceEquals(first, node))
        {
            _ = _nodes.Remove(branch.Item!);
        }

        if (branch.Under is not { } under)
        {
            return;
        }

        Drop(under);
    }

    /// <summary>Lets go of some items and everything under them.</summary>
    /// <param name="level">The items.</param>
    private void Drop(TreeLevel<TItem> level)
    {
        level.Dispose();
        if (level.More is { } more)
        {
            _ = _waiting.Remove(more);
        }

        for (var i = 0; i < level.ItemCount; i++)
        {
            Drop(level.Nodes[i]);
        }
    }

    /// <summary>Finds an item's row, reading the items under others until it is found. Lazy items are not waited for.</summary>
    /// <param name="item">The item, or <see langword="null"/>.</param>
    /// <returns>The row, or <see langword="null"/>.</returns>
    private TreeNode? Find(TItem? item)
    {
        if (item is null || _top is not { } top)
        {
            return null;
        }

        var next = new Queue<TreeLevel<TItem>>();
        next.Enqueue(top);
        while (NodeOf(item) is null && next.TryDequeue(out var level))
        {
            for (var i = 0; i < level.ItemCount; i++)
            {
                var branch = _branches[level.Nodes[i]];
                if (branch.Under is not { } under || (under is { IsRead: false, Lazy: not null }))
                {
                    continue;
                }

                if (!under.IsRead)
                {
                    ReadUnder(under);
                }

                next.Enqueue(under);
            }
        }

        return NodeOf(item);
    }
}
