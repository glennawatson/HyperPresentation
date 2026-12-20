// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The items under a <see cref="TreeNode"/> when they are only read as the node is opened. Give a node one of these, fill it when
/// <see cref="IExpandableRows.ExpandedChanged"/> tells that the node opened, then call <see cref="ILazyTreeRows.ReadAgain"/>.
/// </summary>
[DebuggerDisplay("TreeChildren: {Count} children, MayOpen={MayOpen}")]
public sealed class TreeChildren : Collection<TreeNode>
{
    /// <summary>Gets or sets a value indicating whether the node opens although it has no children yet.</summary>
    public bool MayOpen { get; set; }
}
