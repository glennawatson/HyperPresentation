// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element that shows a tree of nodes and lets the user choose one, such as a <see cref="TreeView"/>. A layout's <c>itemTree</c>
/// fills one from a view model's items, so any element that implements this offers it.
/// </summary>
public interface ITreeRows : IElement
{
    /// <summary>Gets or sets the nodes at the top of the tree.</summary>
    IReadOnlyList<TreeNode> Roots { get; set; }

    /// <summary>Gets or sets the chosen node, or <see langword="null"/> for none.</summary>
    TreeNode? SelectedNode { get; set; }

    /// <summary>Gets the nodes the user chooses.</summary>
    IObservable<TreeNode> SelectedNodeChanged { get; }
}
