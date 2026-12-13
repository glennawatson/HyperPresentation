// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>An item of a tree a tree view is bound to, whose children can be changed to hold any item, itself included.</summary>
/// <param name="name">The item's text.</param>
[DebuggerDisplay("TreeItem {Name}")]
internal sealed class TreeItem(string? name)
{
    /// <summary>Gets the item's text.</summary>
    internal string? Name { get; } = name;

    /// <summary>Gets the items under it.</summary>
    internal List<TreeItem?> Children { get; } = [];
}
