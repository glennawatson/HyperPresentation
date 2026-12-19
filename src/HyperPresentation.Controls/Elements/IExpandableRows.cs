// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A tree whose nodes open and close, such as a <see cref="TreeView"/>. A layout's <c>itemTree</c> keeps the open nodes of an element
/// that implements this in step with its items, through their <c>IsExpanded</c> or the member <c>expanded</c> names.
/// </summary>
public interface IExpandableRows : ITreeRows
{
    /// <summary>Gets the nodes that open and close, by the user or from code. <see cref="IsExpanded"/> tells which of the two a node did.</summary>
    IObservable<TreeNode> ExpandedChanged { get; }

    /// <summary>Gets whether a node is open.</summary>
    /// <param name="node">The node.</param>
    /// <returns><see langword="true"/> when its children show.</returns>
    bool IsExpanded(TreeNode node);

    /// <summary>Opens or closes a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="expanded">Whether to open it.</param>
    void Expand(TreeNode node, bool expanded);
}
