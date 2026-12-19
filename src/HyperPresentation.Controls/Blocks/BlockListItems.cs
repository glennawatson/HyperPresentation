// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Blocks;

/// <summary>Finds the list and the place of each block.</summary>
internal static class BlockListItems
{
    /// <summary>Gets whether bounds cover a point.</summary>
    /// <param name="bounds">The bounds.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns><see langword="true"/> when they do.</returns>
    internal static bool Covers(AccessibleBounds bounds, int x, int y) => x >= bounds.X && x < bounds.X + bounds.Width && y >= bounds.Y && y < bounds.Y + bounds.Height;

    /// <summary>Makes the node of the list.</summary>
    /// <param name="label">The list's name.</param>
    /// <param name="bounds">The list's bounds.</param>
    /// <param name="children">The numbers of the blocks on the screen.</param>
    /// <returns>The node.</returns>
    internal static AccessibleNode ListOf(string label, AccessibleBounds bounds, int[] children)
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
    internal static AccessibleNode ItemOf(BlockListContent content, in LayoutRect view, int index, TextBlock block)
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
