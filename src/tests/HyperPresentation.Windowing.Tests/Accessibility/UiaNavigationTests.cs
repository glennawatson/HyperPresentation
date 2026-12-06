// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks the way UI Automation moves between elements when the tree has gaps. The walk is plain managed code, so these run on every
/// system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaNavigationTests
{
    /// <summary>A direction no walk exists for.</summary>
    private const NavigateDirection NoDirection = (NavigateDirection)99;

    /// <summary>Verifies that the parent of a window is nothing, the parent of an element is its window, and an unknown direction finds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Parent_StopsAtTheWindow()
    {
        using var tree = new ScriptedUiaTree();

        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.Parent)).IsEqualTo(-1);
        await Assert.That(Find(tree, ScriptedUiaTree.ApplicationId, NavigateDirection.Parent)).IsEqualTo(-1);
        await Assert.That(Find(tree, ScriptedUiaTree.ButtonId, NavigateDirection.Parent)).IsEqualTo(ScriptedUiaTree.WindowId);
        await Assert.That(Find(tree, ScriptedUiaTree.ButtonId, NoDirection)).IsEqualTo(-1);
    }

    /// <summary>Verifies that the first and last child skip children the tree no longer holds, and that an element with no children has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Children_SkipTheOnesThatHaveGone()
    {
        using var tree = new ScriptedUiaTree();
        _ = tree.Nodes.Remove(ScriptedUiaTree.ButtonId);
        _ = tree.Nodes.Remove(ScriptedUiaTree.ListItemId);

        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.FirstChild)).IsEqualTo(ScriptedUiaTree.CheckBoxId);
        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.LastChild)).IsEqualTo(ScriptedUiaTree.ExpandId);
        await Assert.That(Find(tree, ScriptedUiaTree.CheckBoxId, NavigateDirection.FirstChild)).IsEqualTo(-1);

        _ = tree.Nodes.Remove(ScriptedUiaTree.CheckBoxId);
        _ = tree.Nodes.Remove(ScriptedUiaTree.EditId);
        _ = tree.Nodes.Remove(ScriptedUiaTree.ExpandId);

        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.FirstChild)).IsEqualTo(-1);
        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.LastChild)).IsEqualTo(-1);
    }

    /// <summary>Verifies that siblings are found in both directions, skipping those that have gone, and that the ends have no sibling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Siblings_AreFoundInBothDirections()
    {
        using var tree = new ScriptedUiaTree();
        _ = tree.Nodes.Remove(ScriptedUiaTree.EditId);

        await Assert.That(Find(tree, ScriptedUiaTree.CheckBoxId, NavigateDirection.NextSibling)).IsEqualTo(ScriptedUiaTree.ExpandId);
        await Assert.That(Find(tree, ScriptedUiaTree.ExpandId, NavigateDirection.PreviousSibling)).IsEqualTo(ScriptedUiaTree.CheckBoxId);
        await Assert.That(Find(tree, ScriptedUiaTree.ButtonId, NavigateDirection.PreviousSibling)).IsEqualTo(-1);
        await Assert.That(Find(tree, ScriptedUiaTree.ListItemId, NavigateDirection.NextSibling)).IsEqualTo(-1);
    }

    /// <summary>Verifies that a window and the application have no siblings, and neither has an element whose parent has gone or does not list it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Siblings_NeedAParentThatListsTheElement()
    {
        using var tree = new ScriptedUiaTree();

        await Assert.That(Find(tree, ScriptedUiaTree.WindowId, NavigateDirection.NextSibling)).IsEqualTo(-1);
        await Assert.That(Find(tree, ScriptedUiaTree.ApplicationId, NavigateDirection.PreviousSibling)).IsEqualTo(-1);

        tree.Nodes[ScriptedUiaTree.WindowId] = tree.Nodes[ScriptedUiaTree.WindowId] with { Children = [ScriptedUiaTree.CheckBoxId] };

        await Assert.That(Find(tree, ScriptedUiaTree.ButtonId, NavigateDirection.NextSibling)).IsEqualTo(-1);

        _ = tree.Nodes.Remove(ScriptedUiaTree.WindowId);

        await Assert.That(Find(tree, ScriptedUiaTree.ButtonId, NavigateDirection.NextSibling)).IsEqualTo(-1);
    }

    /// <summary>Finds the element a walk from an element reaches.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="id">The element the walk starts from.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The element's number, or -1.</returns>
    private static int Find(ScriptedUiaTree tree, int id, NavigateDirection direction) => UiaNavigation.Find(tree, tree.Nodes[id], direction);
}
