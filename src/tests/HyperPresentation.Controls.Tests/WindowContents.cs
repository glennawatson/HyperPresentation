// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Tests;

/// <summary>Walks a published tree from the application down to what the window holds.</summary>
internal static class WindowContents
{
    /// <summary>Gets the window element, the application's only child.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The window element.</returns>
    internal static AccessibleNode Window(IAccessibleTree tree) => tree.Get(tree.Get(tree.RootId)!.Children[0])!;

    /// <summary>Gets the element for the window's content, the window's first child.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The content's element.</returns>
    internal static AccessibleNode Content(IAccessibleTree tree) => tree.Get(Window(tree).Children[0])!;
}
