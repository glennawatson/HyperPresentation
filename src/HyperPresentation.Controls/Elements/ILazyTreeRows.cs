// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A tree whose nodes get their children after they are shown, such as a <see cref="TreeView"/>. A layout's <c>itemTree</c> reads the
/// items under an item of an element that implements this only when the person opens it.
/// </summary>
public interface ILazyTreeRows : IExpandableRows
{
    /// <summary>Gets the nodes that stand for children still to come, each time one comes into view. See <see cref="TreeNode.IsMore"/>.</summary>
    IObservable<TreeNode> MoreShown { get; }

    /// <summary>Shows the tree again after the children of its nodes changed, keeping which nodes are open.</summary>
    void ReadAgain();
}
