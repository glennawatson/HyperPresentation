// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the tree's rows, expanding, choosing and activating.</summary>
public sealed class TreeViewTests
{
    /// <summary>Three rows.</summary>
    private const int Three = 3;

    /// <summary>Two signals.</summary>
    private const int Pair = 2;

    /// <summary>The name of the item with children.</summary>
    private const string BranchName = "Branch";

    /// <summary>Verifies that opening and closing items changes the rows, and that a leaf, an open item and a missing item change nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_ShowsAndHidesRows()
    {
        var leaf = new TreeNode("Leaf");
        var branch = new TreeNode(BranchName, [leaf]);
        var tree = new TreeView { Roots = [branch, new("Other")] };

        var closed = tree.Rows.Count;
        tree.Expand(leaf, true);
        tree.Expand(branch, true);
        var open = tree.Rows.Count;
        tree.Expand(branch, true);
        var isOpen = tree.IsExpanded(branch);
        tree.Expand(branch, false);
        tree.Expand(branch, false);
        var shut = tree.Rows.Count;

        await Assert.That(closed).IsEqualTo(Pair);
        await Assert.That(open).IsEqualTo(Three);
        await Assert.That(isOpen).IsTrue();
        await Assert.That(shut).IsEqualTo(Pair);
        await Assert.That(tree.IsExpanded(null!)).IsFalse();
        await Assert.That(() => tree.Expand(null!, true)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that choosing signals once, rows are chosen by place, and a disabled tree refuses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_AndActivate_Signal()
    {
        var leaf = new TreeNode("Leaf");
        var branch = new TreeNode(BranchName, [leaf]);
        var tree = new TreeView { Roots = [branch] };
        var chosen = new List<TreeNode>();
        var opened = new List<TreeNode>();
        using var watch = tree.SelectedNodeChanged.SubscribeSafe(chosen.Add);
        using var watchOpened = tree.Activated.SubscribeSafe(opened.Add);

        tree.Activate();
        tree.Choose(branch);
        tree.Choose(branch);
        tree.Choose(null!);
        tree.Expand(branch, true);
        tree.ChooseRow(1);
        tree.ChooseRow(-1);
        tree.ChooseRow(Three);
        var row = tree.CurrentRow;
        tree.ActivateRow();
        var rowOf = tree.RowOf(leaf);
        var missing = tree.RowOf(new("Elsewhere"));
        tree.IsEnabled = false;
        tree.Choose(branch);
        tree.Activate();

        await Assert.That(chosen.Count).IsEqualTo(Pair);
        await Assert.That(opened.Count).IsEqualTo(1);
        await Assert.That(row).IsEqualTo(1);
        await Assert.That(rowOf).IsEqualTo(1);
        await Assert.That(missing).IsEqualTo(-1);
    }

    /// <summary>Verifies the row of the chosen item is remembered and found again when it moves.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentRow_FollowsTheChosenItem()
    {
        var leaf = new TreeNode("Leaf");
        var branch = new TreeNode(BranchName, [leaf]);
        var tree = new TreeView { Roots = [branch] };
        var none = tree.CurrentRow;

        tree.Expand(branch, true);
        tree.SelectedNode = leaf;
        var found = tree.CurrentRow;
        var remembered = tree.CurrentRow;
        tree.Expand(branch, false);
        var gone = tree.CurrentRow;

        await Assert.That(none).IsEqualTo(-1);
        await Assert.That(found).IsEqualTo(1);
        await Assert.That(remembered).IsEqualTo(1);
        await Assert.That(gone).IsEqualTo(-1);
    }
}
