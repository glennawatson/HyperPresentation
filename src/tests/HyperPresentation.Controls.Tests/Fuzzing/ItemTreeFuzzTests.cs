// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks a tree view bound to a tree of items against the items: one row per item reached, each row's text and children those of
/// its item, an item that holds itself shown once without its children again, and the selected item's row kept current.
/// </summary>
public sealed class ItemTreeFuzzTests
{
    /// <summary>The most items in a case.</summary>
    private const int MostItems = 20;

    /// <summary>The most presses in a case.</summary>
    private const int MostPresses = 8;

    /// <summary>The side of the window the tree is shown in.</summary>
    private const int Side = 400;

    /// <summary>Halves a length, to find its middle.</summary>
    private const int Halves = 2;

    /// <summary>Gets the shapes of trees: for each item after the first, the item above it, or -1 for a top item.</summary>
    private static Gen<int[]> Parents { get; } = Gen.Int[0, MostItems].SelectMany(static count => Gen.Int[-1, count].Array[count]);

    /// <summary>Verifies that the rows match the items for any tree, back links and selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Rows_MatchTheItems()
    {
        var cases = 0;
        Gen.Select(Parents, Gen.Int[-1, MostItems], Gen.Int[-1, MostItems], static (parents, link, pick) => new TreeCase(parents, link, pick)).Sample(
            shape =>
            {
                _ = Interlocked.Increment(ref cases);
                return RowsHold(shape);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that pressing any row chooses it, and pressing its arrow also opens or closes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPress_ChoosesTheRowAndOnlyTheArrowOpensIt()
    {
        var cases = 0;
        var presses = Gen.Select(Gen.Int[0, MostItems], Gen.Bool, static (row, onArrow) => new RowPress(row, onArrow)).Array[1, MostPresses];
        Gen.Select(Parents, presses).Sample(
            (parents, pressed) =>
            {
                _ = Interlocked.Increment(ref cases);
                return PressesHold(new(parents, -1, -1), pressed);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that the user's choice is read back as the item, a foreign row as none, and that disposal empties the tree.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choice_ReadsBackTheItem()
    {
        using var view = new TreeView();
        using var sources = new Signal<IEnumerable<TreeItem?>?>();
        var failures = new List<Exception>();
        var rows = ItemTrees.Bind(view, sources, static item => item.Name, static item => item.Children, failures.Add);
        var top = new TreeItem("top");
        top.Children.Add(new("under"));
        sources.OnNext([top]);
        var chosen = new List<TreeItem?>();
        using var choices = view.SelectedNodeChanged.SubscribeSafe(node => chosen.Add(rows.ItemOf(node)), failures.Add);

        view.ChooseRow(0);
        TreeNode stranger = new("top");
        var foreign = rows.ItemOf(stranger);
        sources.OnNext(null);
        var emptied = view.Roots.Count;
        rows.Dispose();
        rows.Dispose();

        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(chosen[0]).IsSameReferenceAs(top);
        await Assert.That(foreign).IsNull();
        await Assert.That(rows.ItemOf(null)).IsNull();
        await Assert.That(rows.NodeOf(null)).IsNull();
        await Assert.That(emptied).IsEqualTo(0);
        await Assert.That(rows.Count).IsEqualTo(0);
        await Assert.That(rows.Source).IsNull();
        await Assert.That(failures).IsEmpty();
    }

    /// <summary>Verifies that the selection follows a binding, including one that fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Selection_FollowsTheBinding()
    {
        using var view = new TreeView();
        var failures = new List<Exception>();
        var top = new TreeItem("top");
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<TreeItem?>?>([top]), static item => item.Name, static _ => null, failures.Add);
        using var selected = new Signal<TreeItem?>();
        using var following = rows.FollowSelection(selected, failures.Add);

        selected.OnNext(top);
        var shown = view.SelectedNode;
        selected.OnNext(new("stranger"));
        var cleared = view.SelectedNode;
        selected.OnError(new InvalidOperationException("selection failed"));

        await Assert.That(shown).IsSameReferenceAs(rows.NodeOf(top));
        await Assert.That(cleared).IsNull();
        await Assert.That(failures.Count).IsEqualTo(1);
    }

    /// <summary>Shows a tree in a window and presses its rows.</summary>
    /// <param name="shape">The tree.</param>
    /// <param name="presses">The presses.</param>
    /// <returns><see langword="true"/> when every press did what it should.</returns>
    private static bool PressesHold(TreeCase shape, RowPress[] presses)
    {
        _ = Build(shape, out var roots, out _);
        using var window = new FakeWindow(Side, Side);
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<TreeItem?>?>(roots), static item => item.Name, static item => item.Children, static _ => { });
        using var ui = UiWindow.Attach(window, view, new("Tree", Side, Side));
        ui.Draw();
        foreach (var press in presses)
        {
            var row = press.Row % view.Rows.Count;
            ElementRows.RowIntoView(ui.Host, view);
            var look = ui.Host.Look;
            var height = ElementRows.RowHeight(look, view);
            var y = ElementRows.RowArea(look, view).Y + (row * height) - view.RowViewState.Scroll + (height / Halves);
            if (ElementRows.RowAt(look, view, y) != row)
            {
                // The row is scrolled out of sight.
                continue;
            }

            var shown = view.Rows[row];
            var arrow = ElementRows.ChevronBounds(look, new(view.Bounds.X, y, view.Bounds.Width, 1), shown.Depth);
            var expanded = view.IsExpanded(shown.Node);
            ElementRows.Press(ui.Host, view, press.OnArrow ? arrow.X + (arrow.Width / Halves) : arrow.Right + 1, y);
            var toggled = view.IsExpanded(shown.Node) != expanded;
            if (!ReferenceEquals(view.SelectedNode, shown.Node) || toggled != (press.OnArrow && shown.Node.Children.Count > 0))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds a tree from a case, binds it and checks the rows against it.</summary>
    /// <param name="shape">The case.</param>
    /// <returns><see langword="true"/> when every check holds.</returns>
    private static bool RowsHold(TreeCase shape)
    {
        var items = Build(shape, out var roots, out var links);
        using var view = new TreeView();
        using var sources = new Signal<IEnumerable<TreeItem?>?>();
        var failures = new List<Exception>();
        using var rows = ItemTrees.Bind(view, sources, static item => item.Name, static item => item.Children, failures.Add);
        var picked = shape.Pick >= 0 && shape.Pick < items.Count ? items[shape.Pick] : null;
        rows.Select(picked);
        sources.OnNext(roots);
        sources.OnNext(roots);
        for (var i = 0; i < view.Rows.Count; i++)
        {
            // The items under a row are read as it opens.
            view.Expand(view.Rows[i].Node, true);
        }

        return failures.Count == 0
            && rows.Count == items.Count + links
            && items.TrueForAll(item => rows.NodeOf(item) is { } node && ReferenceEquals(rows.ItemOf(node), item) && node.Text == (item.Name ?? string.Empty))
            && Shows(view.Roots, roots, rows)
            && ReferenceEquals(view.SelectedNode, rows.NodeOf(picked));
    }

    /// <summary>Checks that rows show a level of items, in order, with nulls left out and each row's children those of its item.</summary>
    /// <param name="nodes">The rows.</param>
    /// <param name="items">The items.</param>
    /// <param name="rows">The tree's rows and items.</param>
    /// <returns><see langword="true"/> when they match.</returns>
    private static bool Shows(IReadOnlyList<TreeNode> nodes, List<TreeItem?> items, ItemTree<TreeItem> rows)
    {
        var present = items.FindAll(static item => item is not null);
        if (present.Count != nodes.Count)
        {
            return false;
        }

        for (var i = 0; i < nodes.Count; i++)
        {
            var item = rows.ItemOf(nodes[i]);
            if (!ReferenceEquals(item, present[i]) || (nodes[i].Children.Count > 0 && !Shows(nodes[i].Children, item!.Children, rows)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Builds the items of a case: a tree from the parents, a null among the top items, and back links from one item to the top.</summary>
    /// <param name="shape">The case.</param>
    /// <param name="roots">The top items.</param>
    /// <param name="links">The rows the back links add: an item that holds itself again shows once more, without children.</param>
    /// <returns>Every item, in the order made.</returns>
    private static List<TreeItem> Build(TreeCase shape, out List<TreeItem?> roots, out int links)
    {
        var items = new List<TreeItem>();
        roots = [null];
        for (var i = 0; i <= shape.Parents.Length; i++)
        {
            var item = new TreeItem(int.IsEvenInteger(i) ? i.ToString(CultureInfo.InvariantCulture) : null);
            var parent = i == 0 ? -1 : shape.Parents[i - 1];
            (parent >= 0 && parent < i ? items[parent].Children : roots).Add(item);
            items.Add(item);
        }

        links = 0;
        if (shape.Link >= 0 && shape.Link < items.Count)
        {
            var linked = items[shape.Link];
            linked.Children.Add(linked);
            linked.Children.Add(null);
            links = 1;
        }

        return items;
    }

    /// <summary>One case: the tree's shape, the item linked back to itself, and the item selected.</summary>
    /// <param name="Parents">For each item after the first, the item above it, or -1 for a top item.</param>
    /// <param name="Link">The item that holds itself, or out of range for none.</param>
    /// <param name="Pick">The item selected, or out of range for none.</param>
    private sealed record TreeCase(int[] Parents, int Link, int Pick);

    /// <summary>One press on a row.</summary>
    /// <param name="Row">The row, wrapped to the rows shown.</param>
    /// <param name="OnArrow">Whether the press is on the row's arrow.</param>
    private sealed record RowPress(int Row, bool OnArrow);
}
