// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tree view lists the nodes that show, expands and collapses branches, and keeps its selection on a node.</summary>
public sealed class TreeViewMemberTests
{
    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The most branches the fuzz tree has at each level.</summary>
    private const int MostBranches = 3;

    /// <summary>The deepest level of the fuzz tree.</summary>
    private const int Depth = 3;

    /// <summary>The place of the row under the first folder.</summary>
    private const int FirstChildRow = 1;

    /// <summary>The number of rows when the first folder is open.</summary>
    private const int OpenRows = 4;

    /// <summary>The first folder's name.</summary>
    private const string Documents = "Documents";

    /// <summary>The second folder's name.</summary>
    private const string Pictures = "Pictures";

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Opens a branch.</summary>
        Expand = 0,

        /// <summary>Closes a branch.</summary>
        Collapse = 1,

        /// <summary>Chooses a row.</summary>
        ChooseRow = 2,

        /// <summary>Chooses a node.</summary>
        Choose = 3,
    }

    /// <summary>Verifies that a new tree view has no nodes and nothing selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoNodesAndNothingSelected()
    {
        using var tree = new TreeView();

        using (Assert.Multiple())
        {
            await Assert.That(tree.RowCount).IsEqualTo(0);
            await Assert.That(tree.SelectedNode).IsNull();
            await Assert.That(tree.CurrentRow).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that only the roots show until a branch is opened, and opening it shows its children below it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_ShowsTheChildrenBelowTheBranch()
    {
        var folder = Folder();
        using var tree = new TreeView { Roots = [folder, new(Pictures)] };
        var closed = tree.RowCount;

        tree.Expand(folder, true);

        using (Assert.Multiple())
        {
            await Assert.That(closed).IsEqualTo(FirstChildRow + 1);
            await Assert.That(tree.RowCount).IsEqualTo(OpenRows);
            await Assert.That(tree.Rows[FirstChildRow].Parent).IsEqualTo(0);
            await Assert.That(tree.Rows[FirstChildRow].Depth).IsEqualTo(1);
        }
    }

    /// <summary>Verifies that a node with no children cannot be opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Expand_ALeaf_DoesNothing()
    {
        var leaf = new TreeNode(Pictures);
        using var tree = new TreeView { Roots = [leaf] };

        tree.Expand(leaf, true);

        await Assert.That(tree.IsExpanded(leaf)).IsFalse();
    }

    /// <summary>Verifies that choosing a node selects it and signals once, and choosing it again signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsTheNodeAndSignalsOnce()
    {
        var folder = Folder();
        using var tree = new TreeView { Roots = [folder] };
        var seen = new List<TreeNode>();
        using var watch = tree.SelectedNodeChanged.SubscribeSafe(seen.Add);

        tree.Choose(folder);
        tree.Choose(folder);

        using (Assert.Multiple())
        {
            await Assert.That(seen.Count).IsEqualTo(1);
            await Assert.That(tree.CurrentRow).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a selected node inside a branch that is then closed has no row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CurrentRow_OfANodeInAClosedBranch_IsMinusOne()
    {
        var folder = Folder();
        using var tree = new TreeView { Roots = [folder] };
        tree.Expand(folder, true);
        tree.ChooseRow(FirstChildRow);

        tree.Expand(folder, false);

        await Assert.That(tree.CurrentRow).IsEqualTo(-1);
    }

    /// <summary>Verifies that after any run of opening, closing and choosing, the rows are the nodes that show, in order, each under its parent, and the selected row is the selected node.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfSteps_KeepTheRowsAndSelectionConsistent()
    {
        var shape = Gen.Int[0, MostBranches].Array[0, Depth * MostBranches];
        var step = Gen.Select(Gen.Enum<Target>(), PropertyValues.Int, static (which, number) => new Step(which, number));
        var cases = 0;
        Gen.Select(shape, step.Array[0, MostSteps]).Sample(
            (counts, steps) =>
            {
                _ = Interlocked.Increment(ref cases);
                var nodes = new List<TreeNode>();
                var roots = Grow(counts, 0, nodes);
                using var tree = new TreeView { Roots = roots };
                foreach (var step in steps)
                {
                    Apply(tree, nodes, step);
                    if (!RowsAreConsistent(tree, roots))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the rows consistent and the selected row on the selected node.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheRowsConsistent() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new TreeView { Roots = [Folder(), new(Pictures)] },
            static tree => RowsAreConsistent(tree, tree.Roots))).IsTrue();

    /// <summary>Makes a folder of two files.</summary>
    /// <returns>The folder.</returns>
    private static TreeNode Folder() => new(Documents, [new("Letter"), new("Report")]);

    /// <summary>Makes nodes with a number of children each from a list of counts, in the order they are read, to a fixed depth.</summary>
    /// <param name="counts">The numbers of children to give, read in turn.</param>
    /// <param name="level">The level being made.</param>
    /// <param name="nodes">Every node made, in order.</param>
    /// <returns>The nodes of this level.</returns>
    private static TreeNode[] Grow(int[] counts, int level, List<TreeNode> nodes)
    {
        var count = level < counts.Length ? counts[level] : 0;
        var made = new TreeNode[count];
        for (var index = 0; index < count; index++)
        {
            var children = level + 1 < Depth ? Grow(counts, level + 1, nodes) : [];
            made[index] = new($"Node {level}.{index}", children);
            nodes.Add(made[index]);
        }

        return made;
    }

    /// <summary>Does one step to a tree view.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="nodes">Every node in the tree.</param>
    /// <param name="step">The step.</param>
    private static void Apply(TreeView tree, List<TreeNode> nodes, Step step)
    {
        if (step.Which == Target.ChooseRow)
        {
            tree.ChooseRow(step.Number);
            return;
        }

        if (nodes.Count == 0)
        {
            return;
        }

        var node = nodes[Math.Abs(step.Number % nodes.Count)];
        switch (step.Which)
        {
            case Target.Expand:
            {
                tree.Expand(node, true);
                break;
            }

            case Target.Collapse:
            {
                tree.Expand(node, false);
                break;
            }

            default:
            {
                tree.Choose(node);
                break;
            }
        }
    }

    /// <summary>Checks the rows are the nodes that show, in order, each under its parent, and the selected row is the selected node.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="roots">The tree's roots.</param>
    /// <returns>Whether the rows are consistent.</returns>
    private static bool RowsAreConsistent(TreeView tree, IReadOnlyList<TreeNode> roots)
    {
        var expected = new List<TreeNode>();
        Show(tree, roots, expected);
        if (tree.RowCount != expected.Count)
        {
            return false;
        }

        for (var row = 0; row < expected.Count; row++)
        {
            var parent = tree.Rows[row].Parent;
            var parentFine = parent == -1 ? tree.Rows[row].Depth == 0 : parent < row && tree.Rows[row].Depth == tree.Rows[parent].Depth + 1;
            if (!ReferenceEquals(tree.Rows[row].Node, expected[row]) || !parentFine)
            {
                return false;
            }
        }

        var current = tree.CurrentRow;
        return current == -1 ? tree.SelectedNode is null || tree.RowOf(tree.SelectedNode) == -1 : ReferenceEquals(tree.Rows[current].Node, tree.SelectedNode);
    }

    /// <summary>Lists the nodes that show, each followed by its children when it is open.</summary>
    /// <param name="tree">The tree view.</param>
    /// <param name="nodes">The nodes of one level.</param>
    /// <param name="shown">The nodes that show, in order.</param>
    private static void Show(TreeView tree, IReadOnlyList<TreeNode> nodes, List<TreeNode> shown)
    {
        foreach (var node in nodes)
        {
            shown.Add(node);
            if (tree.IsExpanded(node))
            {
                Show(tree, node.Children, shown);
            }
        }
    }

    /// <summary>One step: what it does, and the node or row it does it to.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Number">Picks the node or row.</param>
    private sealed record Step(Target Which, int Number);
}
