// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A shown row of a tree view: a node and how deep it is.</summary>
/// <param name="Node">The node.</param>
/// <param name="Depth">How many levels down it is; 0 for a root.</param>
/// <param name="Parent">The row of the node it is under, or -1 for a root.</param>
[DebuggerDisplay("TreeRow {Node.Text} at {Depth}")]
internal readonly record struct TreeRow(TreeNode Node, int Depth, int Parent);
