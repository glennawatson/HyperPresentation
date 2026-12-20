// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Items;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a tree reads the items under an item when the person opens it, and follows every collection it read.</summary>
public sealed class LazyTreeTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>The items read at a time.</summary>
    private const int Page = 30;

    /// <summary>The name of the top item.</summary>
    private const string Top = "Top";

    /// <summary>Notches of the wheel that reach any end.</summary>
    private const int FarDown = -1000;

    /// <summary>Verifies that an endless tree is read a level at a time, and opening a branch again reads nothing twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndlessTree_IsReadAsItOpens()
    {
        var asked = new List<string>();
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<string?>?>([Top]), static item => item, Inside, Throw);

        var atFirst = string.Join(' ', asked);
        var couldOpen = view.Roots[0].CanOpen;
        view.Expand(view.Roots[0], true);
        var opened = string.Join(' ', asked);
        view.Expand(view.Roots[0], false);
        view.Expand(view.Roots[0], true);

        await Assert.That(atFirst).IsEqualTo(Top);
        await Assert.That(couldOpen).IsTrue();
        await Assert.That(opened).IsEqualTo("Top Top/a Top/b");
        await Assert.That(asked.Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(view.Rows.Count).IsEqualTo(1 + 1 + 1);
        await Assert.That(rows.Count).IsEqualTo(1 + 1 + 1);

        IEnumerable<string?> Inside(string item)
        {
            asked.Add(item);
            return Enumerable.Range('a', 1 + 1).Select(letter => $"{item}/{(char)letter}");
        }
    }

    /// <summary>Verifies that an item not read yet is looked for and shown, and one that is nowhere selects nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedItem_IsLookedFor()
    {
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<string?>?>([Top]), static item => item, Inside, Throw);

        rows.Select("Top/b/a");
        var found = view.SelectedNode?.Text;
        var row = view.CurrentRow;
        rows.Select("Nowhere");

        await Assert.That(found).IsEqualTo("Top/b/a");
        await Assert.That(row).IsGreaterThan(0);
        await Assert.That(view.SelectedNode).IsNull();

        static IEnumerable<string?> Inside(string item) =>
            item.Length > Top.Length + 1 + 1 + 1 ? [] : [$"{item}/a", $"{item}/b"];
    }

    /// <summary>Verifies that a branch still loading says so in a row the person cannot choose, which loads the rest as it comes into view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BranchStillLoading_HasARowThatSaysSo()
    {
        using var source = new LazyItems<string>(static (skip, take, _) => new([.. Enumerable.Range(skip, take).Select(Name)]), Page);
        var view = new TreeView { Grow = 1, LoadingText = "Reading…" };
        using var driver = new ElementDriver(view, Side, Side);
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<string?>?>([Top]), static item => item, item => item == Top ? source : null, Throw);
        driver.Paint();
        view.Expand(view.Roots[0], true);
        Settle(driver);
        var first = rows.Count;
        var last = view.Rows[^1].Node;
        var said = ((IAccessibleParts)view).DescribePart(driver.Host.Look, view.Rows.Count - 1).Name;
        view.ChooseRow(view.Rows.Count - 1);
        var chosen = view.SelectedNode;

        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(FarDown);
        Settle(driver);

        await Assert.That(first).IsGreaterThan(Page);
        await Assert.That(last.IsMore).IsTrue();
        await Assert.That(said).IsEqualTo("Reading…");
        await Assert.That(chosen).IsNull();
        await Assert.That(rows.Count).IsGreaterThan(first);
        await Assert.That(rows.Count).IsLessThan(Page * Page);
        await Assert.That(view.Rows.Count(static row => row.Node.IsMore)).IsEqualTo(1);
    }

    /// <summary>Verifies that the row for items to come goes once they are all here, and an item that turns out to hold none can no longer be opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BranchThatEnds_LosesItsRow()
    {
        using var inside = new Signal<string>();
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<string?>?>([Top]), static item => item, item => item == Top ? ItemSources.Arriving(inside) : null, Throw);

        view.Expand(view.Roots[0], true);
        var waiting = view.Rows.Count;
        inside.OnNext("One");
        var one = view.Rows.Count;
        inside.OnCompleted();
        var ended = view.Rows.Count;
        rows.Reset([Top]);
        using var view2 = new TreeView();
        using var empty = new Signal<string>();
        using var rows2 = ItemTrees.Bind(view2, Signal.Return<IEnumerable<string?>?>([Top]), static item => item, item => item == Top ? ItemSources.Arriving(empty) : null, Throw);
        view2.Expand(view2.Roots[0], true);
        empty.OnCompleted();

        await Assert.That(waiting).IsEqualTo(1 + 1);
        await Assert.That(one).IsEqualTo(1 + 1 + 1);
        await Assert.That(ended).IsEqualTo(1 + 1);
        await Assert.That(view2.Roots[0].CanOpen).IsFalse();
        await Assert.That(view2.Rows.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that changes at every level are followed, rows that stay keep being open, and an item that gets its first child can be opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Changes_AreFollowedAtEveryLevel()
    {
        var roots = new ObservableCollection<string?> { "A", "B" };
        var under = new ObservableCollection<string?> { "A1" };
        var later = new ObservableCollection<string?>();
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(view, Signal.Return<IEnumerable<string?>?>(roots), static item => item, Inside, Throw);
        view.Expand(view.Roots[0], true);
        rows.Select("A1");

        under.Add("A2");
        roots.Insert(0, "First");
        roots.Add(null);
        var kept = Shown();
        var couldOpen = view.Roots[^1].CanOpen;
        later.Add("B1");
        var canOpen = view.Roots[^1].CanOpen;
        under.RemoveAt(0);
        var dropped = view.SelectedNode;
        under.Add("A1");
        var back = view.SelectedNode?.Text;
        roots.RemoveAt(1);

        await Assert.That(kept).IsEqualTo("First A A1 A2 B");
        await Assert.That(couldOpen).IsFalse();
        await Assert.That(canOpen).IsTrue();
        await Assert.That(dropped).IsNull();
        await Assert.That(back).IsEqualTo("A1");
        await Assert.That(Shown()).IsEqualTo("First B");
        await Assert.That(rows.NodeOf("A2")).IsNull();

        string Shown() => string.Join(' ', view.Rows.Select(static row => row.Node.Text));

        IEnumerable<string?>? Inside(string item) => item switch
        {
            "A" => under,
            "B" => later,
            _ => null,
        };
    }

    /// <summary>Draws until what each frame asks for has loaded.</summary>
    /// <param name="driver">The window.</param>
    private static void Settle(ElementDriver driver)
    {
        for (var i = 0; i < Page; i++)
        {
            driver.Paint();
        }
    }

    /// <summary>Gets an item's name.</summary>
    /// <param name="index">The item.</param>
    /// <returns>The name.</returns>
    private static string Name(int index) => index.ToString(CultureInfo.InvariantCulture);

    /// <summary>Fails the test on a failure nothing expects.</summary>
    /// <param name="error">The failure.</param>
    /// <exception cref="InvalidOperationException">Always.</exception>
    private static void Throw(Exception error) => throw new InvalidOperationException("Nothing here fails.", error);
}
