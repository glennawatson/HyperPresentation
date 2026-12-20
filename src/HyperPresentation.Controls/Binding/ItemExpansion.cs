// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Binding;

/// <summary>Keeps the open nodes of a tree in step with a member of the items they show, both ways.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
[DebuggerDisplay("ItemExpansion: {_propertyName}")]
internal sealed class ItemExpansion<TItem> : IDisposable
{
    /// <summary>The tree's rows and their items.</summary>
    private readonly ItemTree<TItem> _tree;

    /// <summary>The element that shows the nodes.</summary>
    private readonly IExpandableRows _rows;

    /// <summary>The member's name, as an item reports its changes.</summary>
    private readonly string _propertyName;

    /// <summary>Reads whether an item is open.</summary>
    private readonly Func<TItem, bool> _read;

    /// <summary>Writes whether an item is open, or <see langword="null"/> when the member cannot be written.</summary>
    private readonly Action<TItem, bool>? _write;

    /// <summary>The items whose changes are followed.</summary>
    private readonly Dictionary<TreeNode, INotifyPropertyChanged> _followed = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The subscription to the nodes the user opens and closes.</summary>
    private readonly IDisposable _watch;

    /// <summary>Whether the items are being shown, when there is nothing to write back.</summary>
    private bool _isApplying;

    /// <summary>Initializes a new instance of the <see cref="ItemExpansion{TItem}"/> class.</summary>
    /// <param name="tree">The tree's rows and their items.</param>
    /// <param name="rows">The element that shows the nodes.</param>
    /// <param name="propertyName">The member's name.</param>
    /// <param name="read">Reads whether an item is open.</param>
    /// <param name="write">Writes whether an item is open, or <see langword="null"/>.</param>
    /// <param name="onError">Takes a failure of writing an item.</param>
    internal ItemExpansion(ItemTree<TItem> tree, IExpandableRows rows, string propertyName, Func<TItem, bool> read, Action<TItem, bool>? write, Action<Exception> onError)
    {
        _tree = tree;
        _rows = rows;
        _propertyName = propertyName;
        _read = read;
        _write = write;
        _watch = rows.ExpandedChanged.SubscribeSafe(WriteBack, onError);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _watch.Dispose();
        Forget();
    }

    /// <summary>Opens the nodes of the items that are open, and follows the items' later changes.</summary>
    /// <param name="branches">The items. Opening one may read the items under it, which are then applied in turn.</param>
    internal void Apply(List<TreeBranch<TItem>> branches)
    {
        var wasApplying = _isApplying;
        _isApplying = true;
        try
        {
            for (var i = 0; i < branches.Count; i++)
            {
                var branch = branches[i];
                _rows.Expand(branch.Node, _read(branch.Item));
                if (branch.Item is not INotifyPropertyChanged notifier || !_followed.TryAdd(branch.Node, notifier))
                {
                    continue;
                }

                notifier.PropertyChanged += OnItemChanged;
            }
        }
        finally
        {
            _isApplying = wasApplying;
        }
    }

    /// <summary>Stops following the item of a node that is gone.</summary>
    /// <param name="node">The node.</param>
    internal void Forget(TreeNode node)
    {
        if (!_followed.Remove(node, out var notifier))
        {
            return;
        }

        notifier.PropertyChanged -= OnItemChanged;
    }

    /// <summary>Stops following the items.</summary>
    private void Forget()
    {
        foreach (var notifier in _followed.Values)
        {
            notifier.PropertyChanged -= OnItemChanged;
        }

        _followed.Clear();
    }

    /// <summary>Opens or closes the node of an item that says it changed.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="change">What changed.</param>
    private void OnItemChanged(object? sender, PropertyChangedEventArgs change)
    {
        if (!PropertyChanges.Covers(change.PropertyName, _propertyName) || sender is not TItem item || _tree.NodeOf(item) is not { } node)
        {
            return;
        }

        _rows.Expand(node, _read(item));
    }

    /// <summary>Tells an item that the user opened or closed its node.</summary>
    /// <param name="node">The node.</param>
    private void WriteBack(TreeNode node)
    {
        if (_isApplying || _write is null || _tree.ItemOf(node) is not { } item)
        {
            return;
        }

        _write(item, _rows.IsExpanded(node));
    }
}
