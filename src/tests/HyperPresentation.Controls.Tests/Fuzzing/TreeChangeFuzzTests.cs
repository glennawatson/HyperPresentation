// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that a tree bound to collections that change at any level always shows what they hold, with the rows that stay left open.</summary>
public sealed class TreeChangeFuzzTests
{
    /// <summary>The most changes in a case.</summary>
    private const int MostChanges = 24;

    /// <summary>Gets the changes of a case.</summary>
    private static Gen<TreeChange[]> Changes { get; } =
        Gen.Select(Gen.Int[0, MostChanges], Gen.Enum<CollectionChange>(), Gen.Int[0, MostChanges], Gen.Int[0, MostChanges], Change).Array[1, MostChanges];

    /// <summary>Verifies that the rows match the collections after every change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Rows_FollowEveryChange()
    {
        var cases = 0;
        Changes.Sample(
            changes =>
            {
                _ = Interlocked.Increment(ref cases);
                return RowsHold(changes);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes the changes one by one, checking the tree after each.</summary>
    /// <param name="changes">The changes.</param>
    /// <returns><see langword="true"/> when the tree matched each time.</returns>
    private static bool RowsHold(TreeChange[] changes)
    {
        var made = 0;
        ObservableCollection<Branch> roots = [New(ref made)];
        using var view = new TreeView();
        var failures = new List<Exception>();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<Branch?>?>(roots), static item => item.Name, static item => item.Children, failures.Add);
        OpenAll(view);
        foreach (var change in changes)
        {
            var open = Opened(view, rows);
            var items = new List<Branch>();
            Walk(roots, items);
            var at = change.Under % (items.Count + 1);
            Apply(at == items.Count ? roots : items[at].Children, change.Step, ref made);
            items.Clear();
            Walk(roots, items);
            if (!StayedOpen(view, rows, open, items))
            {
                return false;
            }

            OpenAll(view);
            if (!Shows(view, rows, items))
            {
                return false;
            }
        }

        return failures.Count == 0;
    }

    /// <summary>Checks that the rows are the items, in order.</summary>
    /// <param name="view">The tree.</param>
    /// <param name="rows">The tree's items.</param>
    /// <param name="items">The items, in the order they show.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool Shows(TreeView view, ItemTree<Branch> rows, List<Branch> items)
    {
        if (view.Rows.Count != items.Count || rows.Count != items.Count)
        {
            return false;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (!ReferenceEquals(rows.ItemOf(view.Rows[i].Node), items[i]) || view.Rows[i].Node.Text != items[i].Name)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks that the items that were open and are still there are open.</summary>
    /// <param name="view">The tree.</param>
    /// <param name="rows">The tree's items.</param>
    /// <param name="open">The items open before the change.</param>
    /// <param name="items">The items there are now.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private static bool StayedOpen(TreeView view, ItemTree<Branch> rows, List<Branch> open, List<Branch> items) =>
        open.TrueForAll(item => item.Children.Count == 0 || !items.Contains(item) || (rows.NodeOf(item) is { } node && view.IsExpanded(node)));

    /// <summary>Gets the items whose rows are open.</summary>
    /// <param name="view">The tree.</param>
    /// <param name="rows">The tree's items.</param>
    /// <returns>The items.</returns>
    private static List<Branch> Opened(TreeView view, ItemTree<Branch> rows)
    {
        var open = new List<Branch>();
        foreach (var row in view.Rows)
        {
            if (view.IsExpanded(row.Node) && rows.ItemOf(row.Node) is { } item)
            {
                open.Add(item);
            }
        }

        return open;
    }

    /// <summary>Opens every row there is, and those that show as they open.</summary>
    /// <param name="view">The tree.</param>
    private static void OpenAll(TreeView view)
    {
        for (var i = 0; i < view.Rows.Count; i++)
        {
            view.Expand(view.Rows[i].Node, true);
        }
    }

    /// <summary>Lists items in the order a fully open tree shows them.</summary>
    /// <param name="level">The items of one level.</param>
    /// <param name="items">Takes the items.</param>
    private static void Walk(ObservableCollection<Branch> level, List<Branch> items)
    {
        foreach (var item in level)
        {
            items.Add(item);
            Walk(item.Children, items);
        }
    }

    /// <summary>Makes one change to a collection.</summary>
    /// <param name="level">The collection.</param>
    /// <param name="step">The change.</param>
    /// <param name="made">How many items were made.</param>
    private static void Apply(ObservableCollection<Branch> level, CollectionStep step, ref int made)
    {
        if (level.Count == 0)
        {
            level.Add(New(ref made));
            return;
        }

        var first = step.First % level.Count;
        switch (step.Kind)
        {
            case CollectionChange.Remove:
            {
                level.RemoveAt(first);
                break;
            }

            case CollectionChange.Move:
            {
                level.Move(first, step.Second % level.Count);
                break;
            }

            case CollectionChange.Replace:
            {
                level[first] = New(ref made);
                break;
            }

            case CollectionChange.Clear:
            {
                level.Clear();
                break;
            }

            default:
            {
                level.Insert(step.Kind == CollectionChange.Add ? level.Count : first, New(ref made));
                break;
            }
        }
    }

    /// <summary>Makes a change.</summary>
    /// <param name="under">Picks the item whose collection changes, or the top one.</param>
    /// <param name="kind">The kind of change.</param>
    /// <param name="first">The first place it uses.</param>
    /// <param name="second">The second place it uses.</param>
    /// <returns>The change.</returns>
    private static TreeChange Change(int under, CollectionChange kind, int first, int second) => new(under, new(kind, first, second));

    /// <summary>Makes an item.</summary>
    /// <param name="made">How many items were made.</param>
    /// <returns>The item.</returns>
    private static Branch New(ref int made)
    {
        made++;
        return new(made.ToString(CultureInfo.InvariantCulture), []);
    }

    /// <summary>One change.</summary>
    /// <param name="Under">Picks the item whose collection changes, or the top one.</param>
    /// <param name="Step">The change.</param>
    private sealed record TreeChange(int Under, CollectionStep Step);

    /// <summary>An item that holds others.</summary>
    /// <param name="Name">Its name.</param>
    /// <param name="Children">The items it holds.</param>
    private sealed record Branch(string Name, ObservableCollection<Branch> Children);
}
