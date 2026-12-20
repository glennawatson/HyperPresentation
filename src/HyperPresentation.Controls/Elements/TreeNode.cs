// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One item in a tree view and the items under it. A tree view tells nodes apart by reference, so two nodes with the same text stay separate.</summary>
/// <param name="Text">The text shown.</param>
/// <param name="Children">The items under it; empty for a leaf.</param>
[DebuggerDisplay("TreeNode {Text}: {Children.Count} children")]
public sealed record TreeNode(string Text, IReadOnlyList<TreeNode> Children)
{
    /// <summary>Initializes a new instance of the <see cref="TreeNode"/> class with no children.</summary>
    /// <param name="text">The text shown.</param>
    public TreeNode(string text)
        : this(text, [])
    {
    }

    /// <summary>
    /// Gets a value indicating whether the node stands for children still to come. The tree shows its loading text for it, the person
    /// cannot choose it, and <see cref="ILazyTreeRows.MoreShown"/> tells when it comes into view.
    /// </summary>
    public bool IsMore { get; init; }

    /// <summary>Gets a value indicating whether the node can be opened: it has children, or <see cref="TreeChildren"/> that may come.</summary>
    public bool CanOpen => Children.Count > 0 || Children is TreeChildren { MayOpen: true };
}
