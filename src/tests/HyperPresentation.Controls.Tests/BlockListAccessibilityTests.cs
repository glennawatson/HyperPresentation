// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list reads to screen readers as a list of headings and items with their places, and that readers can choose and focus blocks.</summary>
public sealed class BlockListAccessibilityTests
{
    /// <summary>The blocks of the list.</summary>
    private const int Long = 100;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>The name of the list.</summary>
    private const string Title = "Chapter one";

    /// <summary>A block that is not a heading.</summary>
    private const int Paragraph = 1;

    /// <summary>Checks the list node names the blocks on the screen and each block gives its text, role, heading level and place in the list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tree_DescribesTheListAndItsBlocks()
    {
        using var fixture = Watched(out var tree, out _);
        var list = tree.Get(tree.RootId);
        var heading = tree.Get(BlockListTree.FirstItem);
        var paragraph = tree.Get(BlockListTree.FirstItem + Paragraph);

        await Assert.That(list!.Role).IsEqualTo(AccessibleRole.List);
        await Assert.That(list.Name).IsEqualTo(Title);
        await Assert.That(list.Children.Length).IsGreaterThan(1);
        await Assert.That(list.Children[0]).IsEqualTo(BlockListTree.FirstItem);
        await Assert.That(heading!.Role).IsEqualTo(AccessibleRole.Heading);
        await Assert.That(heading.HeadingLevel).IsEqualTo(1);
        await Assert.That(heading.PositionInSet).IsEqualTo(1);
        await Assert.That(heading.SetSize).IsEqualTo(Long);
        await Assert.That(heading.ParentId).IsEqualTo(tree.RootId);
        await Assert.That(paragraph!.Role).IsEqualTo(AccessibleRole.ListItem);
        await Assert.That(paragraph.Name).IsEqualTo(BlockSamples.Blocks(Paragraph + 1)[Paragraph].Text);
        await Assert.That(paragraph.PositionInSet).IsEqualTo(Paragraph + 1);
        await Assert.That(paragraph.Actions).Contains(AccessibleActions.Click);
        await Assert.That(tree.Get(BlockListTree.FirstItem + Long)).IsNull();
        await Assert.That(tree.Get(0)).IsNull();
    }

    /// <summary>Checks a point on a block finds the block, one beside the column finds the list, and one outside finds nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HitTest_FindsTheBlockUnderThePoint()
    {
        using var fixture = Watched(out var tree, out _);
        var heading = tree.Get(BlockListTree.FirstItem)!;
        var x = heading.Bounds.X + (heading.Bounds.Width / (1 + 1));
        var y = heading.Bounds.Y + (heading.Bounds.Height / (1 + 1));

        await Assert.That(tree.HitTest(x, y)).IsEqualTo(heading.Id);
        await Assert.That(tree.HitTest(0, y)).IsEqualTo(tree.RootId);
        await Assert.That(tree.HitTest(-1, -1)).IsEqualTo(-1);
    }

    /// <summary>Checks a reader's click chooses a block and makes it current, and other actions and blocks are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoAction_ChoosesTheBlock()
    {
        using var fixture = Watched(out var tree, out _);
        var chosen = new List<int>();
        using var watch = fixture.List.Chosen.SubscribeSafe(chosen.Add);

        var clicked = tree.DoAction(BlockListTree.FirstItem + Paragraph, 0);
        var other = tree.DoAction(BlockListTree.FirstItem + Paragraph, 1);
        var missing = tree.DoAction(BlockListTree.FirstItem + Long, 0);
        var before = tree.DoAction(0, 0);

        await Assert.That(clicked).IsTrue();
        await Assert.That(other || missing || before).IsFalse();
        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(chosen[0]).IsEqualTo(Paragraph);
        await Assert.That(fixture.List.Current).IsEqualTo(Paragraph);
    }

    /// <summary>Checks a reader's focus makes a block current and is reported as the focus once the frame is drawn, and other blocks are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Focus_MovesTheCurrentBlockAndIsReported()
    {
        using var fixture = Watched(out var tree, out var changes);
        var before = tree.FocusedId;

        var focused = tree.Focus(BlockListTree.FirstItem + Paragraph);
        var missing = tree.Focus(BlockListTree.FirstItem + Long);
        var unknown = tree.Focus(0);
        fixture.Settle();
        var after = tree.FocusedId;
        var node = tree.Get(BlockListTree.FirstItem + Paragraph);
        fixture.List.Current = -1;
        fixture.Settle();

        await Assert.That(before).IsEqualTo(-1);
        await Assert.That(focused).IsTrue();
        await Assert.That(missing || unknown).IsFalse();
        await Assert.That(after).IsEqualTo(BlockListTree.FirstItem + Paragraph);
        await Assert.That((node!.States & AccessibleStates.Selected) != 0).IsTrue();
        await Assert.That(changes.Count(static change => change.Kind == AccessibleChangeKind.Focus)).IsEqualTo(1);
        await Assert.That(tree.FocusedId).IsEqualTo(-1);
        await Assert.That(tree.SetCaret(BlockListTree.FirstItem, 0)).IsFalse();
    }

    /// <summary>Checks the window's accessibility tree carries the list as a child of its block list, with the blocks below it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_MountsTheListBelowTheBlockList()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.List.Label = Title;
        using var reader = ElementAccessibility.Attach(fixture.Driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);
        fixture.Settle();
        var node = reader.Get(reader.IdOf(fixture.Pane));
        var mounted = reader.Get(node!.Children[0]);
        var first = reader.Get(mounted!.Children[0]);
        var hit = reader.HitTest((int)fixture.BoxOf(0).X + 1, (int)fixture.BoxOf(0).Y + 1);
        var chosen = new List<int>();
        using var choice = fixture.List.Chosen.SubscribeSafe(chosen.Add);
        var acted = reader.DoAction(first!.Id, 0);

        await Assert.That(mounted.Role).IsEqualTo(AccessibleRole.List);
        await Assert.That(mounted.Name).IsEqualTo(Title);
        await Assert.That(first.Role).IsEqualTo(AccessibleRole.Heading);
        await Assert.That(hit).IsEqualTo(first.Id);
        await Assert.That(acted).IsTrue();
        await Assert.That(chosen.Count).IsEqualTo(1);
    }

    /// <summary>Makes a list a screen reader is watching, drawn once with its tree read.</summary>
    /// <param name="tree">Receives the list's tree.</param>
    /// <param name="changes">Receives the changes the tree reports.</param>
    /// <returns>The fixture.</returns>
    private static BlockListFixture Watched(out IAccessibleTree tree, out List<AccessibleChange> changes)
    {
        var list = new BlockList { Source = BlockSamples.Source(Long, Group), Label = Title };
        var fixture = new BlockListFixture(list);
        tree = fixture.Pane.AccessibleContent!;
        var reported = new List<AccessibleChange>();
        _ = tree.Changes.SubscribeSafe(reported.Add);
        changes = reported;
        fixture.List.Highlights = BlockSamples.Highlights();
        fixture.Settle();
        return fixture;
    }
}
