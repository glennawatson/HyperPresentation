// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Binding;

/// <summary>An item of an <see cref="ItemTree{TItem}"/> and the node that shows it.</summary>
/// <typeparam name="TItem">The item type.</typeparam>
/// <param name="item">The item.</param>
/// <param name="node">The node.</param>
/// <param name="within">The items it is among.</param>
[DebuggerDisplay("TreeBranch: {Node.Text}")]
internal sealed class TreeBranch<TItem>(TItem item, TreeNode node, TreeLevel<TItem> within)
{
    /// <summary>Gets the item.</summary>
    internal TItem Item => item;

    /// <summary>Gets the node.</summary>
    internal TreeNode Node => node;

    /// <summary>Gets the item it is under, or <see langword="null"/> for a root.</summary>
    internal TreeBranch<TItem>? Parent => within.Owner;

    /// <summary>Gets or sets the items under it, or <see langword="null"/> for an item that is already above itself.</summary>
    internal TreeLevel<TItem>? Under { get; set; }

    /// <summary>Gets whether an item is this one or one above it, which would make the tree endless.</summary>
    /// <param name="other">The item.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal bool IsWithin(TItem other)
    {
        for (var branch = this; branch is not null; branch = branch.Parent)
        {
            if (EqualityComparer<TItem>.Default.Equals(branch.Item, other))
            {
                return true;
            }
        }

        return false;
    }
}
