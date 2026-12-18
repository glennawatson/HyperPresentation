// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What a screen reader sees of a block list at one moment: the list and the blocks on the screen. It never changes once built.</summary>
/// <param name="Key">What it was built from.</param>
/// <param name="List">The list.</param>
/// <param name="Items">The blocks on the screen that are in hand, in order.</param>
/// <param name="FocusedId">The number of the current block when it is among them, or -1.</param>
[DebuggerDisplay("BlockListSnapshot: {Items.Length} items")]
public sealed record BlockListSnapshot(BlockListKey Key, AccessibleNode List, AccessibleNode[] Items, int FocusedId)
{
    /// <summary>Gets the view of a list that has nothing on the screen.</summary>
    public static BlockListSnapshot Empty { get; } = new(default, ListOf(string.Empty, default, []), [], -1);

    /// <summary>Builds the view from the blocks in hand.</summary>
    /// <param name="content">The list.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <param name="label">The name of the list.</param>
    /// <param name="key">What the view is built from.</param>
    /// <returns>The view.</returns>
    public static BlockListSnapshot Build(BlockListContent content, in LayoutRect view, string label, in BlockListKey key)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(label);
        var items = new List<AccessibleNode>();
        var focused = -1;
        for (var i = Math.Max(0, content.FirstShown); i <= content.LastShown; i++)
        {
            if (content.Store.Get(i) is not { } block)
            {
                continue;
            }

            items.Add(ItemOf(content, view, i, block));
            focused = i == content.Current ? BlockListTree.FirstItem + i : focused;
        }

        var ids = new int[items.Count];
        for (var i = 0; i < ids.Length; i++)
        {
            ids[i] = items[i].Id;
        }

        var bounds = new AccessibleBounds(0, 0, (int)Math.Round(view.Width), (int)Math.Round(view.Height));
        return new(key, ListOf(label, bounds, ids), [.. items], focused);
    }

    /// <summary>Gets a node by number.</summary>
    /// <param name="id">The number.</param>
    /// <returns>The node, or <see langword="null"/> when it is not in the view.</returns>
    public AccessibleNode? Get(int id) => id == BlockListTree.Root ? List : Array.Find(Items, item => item.Id == id);

    /// <summary>Finds the deepest node at a point of the canvas.</summary>
    /// <param name="x">Pixels from the left of the canvas.</param>
    /// <param name="y">Pixels from the top of the canvas.</param>
    /// <returns>The node's number, or -1.</returns>
    public int HitTest(int x, int y)
    {
        if (Array.Find(Items, node => Covers(node.Bounds, x, y)) is { } item)
        {
            return item.Id;
        }

        return Covers(List.Bounds, x, y) ? BlockListTree.Root : -1;
    }

    /// <summary>Gets whether bounds cover a point.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    private static bool Covers(AccessibleBounds bounds, int x, int y) => x >= bounds.X && x < bounds.X + bounds.Width && y >= bounds.Y && y < bounds.Y + bounds.Height;

    /// <summary>Makes the node of the list.</summary>
    /// <param name="label">The list's name.</param>
    /// <param name="bounds">The list's bounds.</param>
    /// <param name="children">The numbers of the blocks on the screen.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode ListOf(string label, AccessibleBounds bounds, int[] children)
    {
        const AccessibleStates states = AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Vertical;
        return new(BlockListTree.Root, -1, AccessibleRole.List, label, string.Empty, states, bounds, children, 0, 0, 0, string.Empty, [], null, 0);
    }

    /// <summary>Makes the node of a block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <param name="index">The block's place in the list.</param>
    /// <param name="block">The block.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode ItemOf(BlockListContent content, in LayoutRect view, int index, TextBlock block)
    {
        var bounds = new AccessibleBounds(
            (int)Math.Round(content.ColumnX - view.X),
            (int)Math.Round(content.Flow.TopOf(index) - content.Pane.Scroll.Y),
            (int)Math.Round(content.ColumnWidth),
            (int)Math.Round(content.Flow.HeightOf(index)));
        var states = AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Selectable | (index == content.Current ? AccessibleStates.Selected : AccessibleStates.None);
        return new(
            BlockListTree.FirstItem + index,
            BlockListTree.Root,
            block.HeadingLevel > 0 ? AccessibleRole.Heading : AccessibleRole.ListItem,
            block.Text,
            string.Empty,
            states,
            bounds,
            [],
            block.HeadingLevel,
            index + 1,
            content.Store.Count,
            string.Empty,
            [AccessibleActions.Click],
            null,
            0);
    }
}
