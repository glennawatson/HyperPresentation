// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Windowing.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Platform.Browser;

/// <summary>
/// Publishes the accessible tree of a browser window as ARIA: a mirror of the tree made of elements inside the canvas, which a
/// browser hands to a screen reader in place of the picture. It keeps the mirror in step with the tree's changes, and carries a
/// screen reader's use of an element back to the tree.
/// </summary>
[DebuggerDisplay("BrowserAccessibilityBridge: attached {Tree != null}, {_children.Count} elements")]
public sealed class BrowserAccessibilityBridge : IAccessibilityBridge
{
    /// <summary>The page's mirror.</summary>
    private readonly IAriaPage _page;

    /// <summary>The children of each element in the mirror, by the element's number.</summary>
    private readonly Dictionary<int, int[]> _children = [];

    /// <summary>The subscription to the tree's changes.</summary>
    private IDisposable? _following;

    /// <summary>Initializes a new instance of the <see cref="BrowserAccessibilityBridge"/> class.</summary>
    /// <param name="page">The page's mirror, which the bridge owns.</param>
    public BrowserAccessibilityBridge(IAriaPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        _page = page;
    }

    /// <summary>Gets the tree being served, or <see langword="null"/> before one is attached.</summary>
    public IAccessibleTree? Tree { get; private set; }

    /// <summary>
    /// Gets a value indicating whether an assistive technology may be reading the window. A browser never says whether one is, so a
    /// window with a tree is always read as if one were.
    /// </summary>
    public bool IsAssistiveTechnologyActive => Tree is not null;

    /// <inheritdoc/>
    public void Attach(IAccessibleTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        Clear();
        Tree = tree;
        _page.Listen(Activate);
        Add(tree, tree.RootId);
        _page.SetRoot(tree.RootId);
        _page.SetFocus(tree.FocusedId);
        _following = tree.Changes.SubscribeSafe(change => Apply(tree, change));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Clear();
        _page.Dispose();
    }

    /// <summary>Carries a screen reader's use of an element to the tree: the element takes the focus and its first action is done.</summary>
    /// <param name="id">The element's number.</param>
    private void Activate(int id)
    {
        if (Tree is not { } tree || tree.Get(id) is not { } node)
        {
            return;
        }

        _ = tree.Focus(id);
        if (node.Actions.Length > 0)
        {
            _ = tree.DoAction(id, 0);
        }
    }

    /// <summary>Brings the mirror in step with one change of the tree.</summary>
    /// <param name="tree">The tree that changed.</param>
    /// <param name="change">The change.</param>
    private void Apply(IAccessibleTree tree, AccessibleChange change)
    {
        switch (change.Kind)
        {
            case AccessibleChangeKind.Added or AccessibleChangeKind.Children:
            {
                Add(tree, change.NodeId);
                break;
            }

            case AccessibleChangeKind.Removed:
            {
                Remove(change.NodeId);
                break;
            }

            case AccessibleChangeKind.Focus:
            {
                _page.SetFocus(tree.FocusedId);
                break;
            }

            case AccessibleChangeKind.Announcement:
            {
                _page.Announce(change.Message ?? string.Empty);
                break;
            }

            case AccessibleChangeKind.Bounds or AccessibleChangeKind.Caret:
            {
                // The mirror has no boxes and no caret of its own: the picture shows both.
                break;
            }

            default:
            {
                if (tree.Get(change.NodeId) is { } node && _children.ContainsKey(node.Id))
                {
                    _page.SetElement(node.Id, AriaElements.Describe(node));
                }

                break;
            }
        }
    }

    /// <summary>Puts an element and everything under it in the mirror, and takes out the children it no longer has.</summary>
    /// <param name="tree">The tree the element is in.</param>
    /// <param name="id">The element's number.</param>
    private void Add(IAccessibleTree tree, int id)
    {
        if (tree.Get(id) is not { } node)
        {
            return;
        }

        if (_children.TryGetValue(id, out var before))
        {
            foreach (var child in before)
            {
                if (Array.IndexOf(node.Children, child) < 0)
                {
                    Remove(child);
                }
            }
        }

        _children[id] = node.Children;
        _page.SetElement(id, AriaElements.Describe(node));
        foreach (var child in node.Children)
        {
            if (!_children.ContainsKey(child))
            {
                Add(tree, child);
            }
        }

        _page.SetChildren(id, node.Children);
    }

    /// <summary>Takes an element and everything under it out of the mirror.</summary>
    /// <param name="id">The element's number.</param>
    private void Remove(int id)
    {
        if (!_children.Remove(id, out var children))
        {
            return;
        }

        foreach (var child in children)
        {
            Remove(child);
        }

        _page.Remove(id);
    }

    /// <summary>Stops following the tree and empties the mirror.</summary>
    private void Clear()
    {
        _following?.Dispose();
        _following = null;
        if (Tree is { } tree)
        {
            Remove(tree.RootId);
        }

        Tree = null;
    }
}
