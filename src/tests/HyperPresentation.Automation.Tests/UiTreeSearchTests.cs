// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Automation.Tests;

/// <summary>Checks that a search finds the elements a locator names, in order and once each, in trees well and badly formed.</summary>
public sealed class UiTreeSearchTests
{
    /// <summary>The number of the application element.</summary>
    private const int Application = 1;

    /// <summary>The number of the window element.</summary>
    private const int Window = 2;

    /// <summary>The number of the outer group.</summary>
    private const int Outer = 3;

    /// <summary>The number of the group inside the outer one.</summary>
    private const int Inner = 4;

    /// <summary>The number of the button in the outer group.</summary>
    private const int First = 5;

    /// <summary>The number of the button in the inner group.</summary>
    private const int Second = 6;

    /// <summary>The number of the button beside the groups.</summary>
    private const int Third = 7;

    /// <summary>A number no element has.</summary>
    private const int Gone = 99;

    /// <summary>The most elements a fuzzed tree has.</summary>
    private const int MostNodes = 12;

    /// <summary>The name of the window element.</summary>
    private const string MainWindow = "Main window";

    /// <summary>Verifies that a search of the whole tree finds matches in the order a reader meets them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_InTheWholeTree_FindsMatchesInReadingOrder()
    {
        var scratch = new UiSearchScratch();

        UiTreeSearch.Find(Tree(), Locator(null, UiQuery.ByRole(AccessibleRole.Button), UiLocator.EveryMatch), scratch);

        await Assert.That(scratch.Found.Select(static node => node.Id)).IsEquivalentTo([First, Second, Third]);
    }

    /// <summary>Verifies that a search below a locator leaves out that locator's own elements and what lies beside them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_BelowALocator_FindsOnlyWhatLiesBelow()
    {
        var scratch = new UiSearchScratch();
        var groups = Locator(null, UiQuery.ByRole(AccessibleRole.Group), UiLocator.EveryMatch);

        UiTreeSearch.Find(Tree(), Locator(groups, UiQuery.ByRole(AccessibleRole.Button), UiLocator.EveryMatch), scratch);
        int[] below = [.. scratch.Found.Select(static node => node.Id)];
        UiTreeSearch.Find(Tree(), Locator(groups, UiQuery.ByRole(AccessibleRole.Group), UiLocator.EveryMatch), scratch);
        int[] nested = [.. scratch.Found.Select(static node => node.Id)];
        UiTreeSearch.Find(Tree(), Locator(Locator(null, UiQuery.ByRole(AccessibleRole.Group), 1), UiQuery.ByRole(AccessibleRole.Button), UiLocator.EveryMatch), scratch);
        int[] belowSecond = [.. scratch.Found.Select(static node => node.Id)];

        await Assert.That(below).IsEquivalentTo([First, Second]);
        await Assert.That(nested).IsEquivalentTo([Inner]);
        await Assert.That(belowSecond).IsEquivalentTo([Second]);
    }

    /// <summary>Verifies that an index keeps one match, the last or none.</summary>
    /// <param name="index">The locator's index.</param>
    /// <param name="expected">The number of the element kept, or -1 for none.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, First)]
    [Arguments(1, Second)]
    [Arguments(UiLocator.LastMatch, Third)]
    [Arguments(MostNodes, -1)]
    public async Task Find_WithAnIndex_KeepsOneMatch(int index, int expected)
    {
        var scratch = new UiSearchScratch();

        UiTreeSearch.Find(Tree(), Locator(null, UiQuery.ByRole(AccessibleRole.Button), index), scratch);

        await Assert.That(scratch.Found.Select(static node => node.Id)).IsEquivalentTo(expected < 0 ? [] : new[] { expected });
    }

    /// <summary>Verifies that the last of no matches is none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_TheLastOfNoMatches_FindsNone()
    {
        var scratch = new UiSearchScratch();

        UiTreeSearch.Find(Tree(), Locator(null, UiQuery.ByRole(AccessibleRole.Slider), UiLocator.LastMatch), scratch);

        await Assert.That(scratch.Found).IsEmpty();
    }

    /// <summary>Verifies that a tree that lists a missing element, lists one twice or loops back on itself is read once and to the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_InABadlyFormedTree_ReadsEachElementOnce()
    {
        var scratch = new UiSearchScratch();
        var tree = new ListedTree { RootId = Application }
            .Add(Application, -1, AccessibleRole.Application, "App", Window, Window, Gone)
            .Add(Window, Application, AccessibleRole.Window, MainWindow, First, Application, Window)
            .Add(First, Window, AccessibleRole.Button, "One", Window, First);

        UiTreeSearch.Find(tree, Locator(null, UiQuery.ByRole(AccessibleRole.Button), UiLocator.EveryMatch), scratch);
        int[] whole = [.. scratch.Found.Select(static node => node.Id)];
        UiTreeSearch.Find(tree, Locator(Locator(null, UiQuery.ByRole(AccessibleRole.Window), UiLocator.EveryMatch), UiQuery.ByRole(AccessibleRole.Window), UiLocator.EveryMatch), scratch);

        await Assert.That(whole).IsEquivalentTo([First]);
        await Assert.That(scratch.Found.Select(static node => node.Id)).IsEquivalentTo([Window]);
    }

    /// <summary>Verifies whether an element is another or lies below it, in a good tree and in one whose parents loop.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsWithin_WalksUpToTheAncestor()
    {
        var scratch = new UiSearchScratch();
        var tree = Tree();
        var looped = new ListedTree { RootId = Application }
            .Add(Application, Window, AccessibleRole.Application, "App", Window)
            .Add(Window, Application, AccessibleRole.Window, MainWindow, Application);

        await Assert.That(UiTreeSearch.IsWithin(tree, Second, Second, scratch)).IsTrue();
        await Assert.That(UiTreeSearch.IsWithin(tree, Second, Outer, scratch)).IsTrue();
        await Assert.That(UiTreeSearch.IsWithin(tree, Third, Outer, scratch)).IsFalse();
        await Assert.That(UiTreeSearch.IsWithin(tree, -1, Outer, scratch)).IsFalse();
        await Assert.That(UiTreeSearch.IsWithin(tree, Gone, Outer, scratch)).IsFalse();
        await Assert.That(UiTreeSearch.IsWithin(looped, Window, Gone, scratch)).IsFalse();
    }

    /// <summary>Verifies that a search and a walk refuse missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Find_RefusesMissingArguments()
    {
        var scratch = new UiSearchScratch();
        var locator = Locator(null, UiQuery.ByRole(AccessibleRole.Button), UiLocator.EveryMatch);

        await Assert.That(() => UiTreeSearch.Find(null!, locator, scratch)).Throws<ArgumentNullException>();
        await Assert.That(() => UiTreeSearch.Find(Tree(), null!, scratch)).Throws<ArgumentNullException>();
        await Assert.That(() => UiTreeSearch.Find(Tree(), locator, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => UiTreeSearch.IsWithin(null!, 1, 1, scratch)).Throws<ArgumentNullException>();
        await Assert.That(static () => UiTreeSearch.IsWithin(Tree(), 1, 1, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>
    /// Fuzzes trees whose elements list any numbers as children and parents, loops and missing elements included: a search ends, finds
    /// each element at most once, finds only elements the query takes, and a walk up the tree ends.
    /// </summary>
    [Test]
    [Category("Fuzz")]
    public void AnyTree_IsSearchedOnceAndToTheEnd() =>
        Gen.Select(
                Gen.Select(Gen.Int[-1, MostNodes], Gen.Bool, Gen.Int[0, MostNodes].Array[0, MostNodes]).Array[1, MostNodes],
                Gen.Int[UiLocator.LastMatch, MostNodes],
                Gen.Bool)
            .Sample(
                static (nodes, index, belowGroups) =>
                {
                    var tree = new ListedTree { RootId = 0 };
                    for (var i = 0; i < nodes.Length; i++)
                    {
                        var (parent, isButton, children) = nodes[i];
                        _ = tree.Add(i, parent, isButton ? AccessibleRole.Button : AccessibleRole.Group, "Node", children);
                    }

                    var scratch = new UiSearchScratch();
                    var scope = belowGroups ?Locator(null, UiQuery.ByRole(AccessibleRole.Group), UiLocator.EveryMatch) : null;
                    UiTreeSearch.Find(tree, Locator(scope, UiQuery.ByRole(AccessibleRole.Button), index), scratch);
                    var found = scratch.Found;
                    var distinct = found.Select(static node => node.Id).Distinct().Count() == found.Count;
                    var buttons = found.TrueForAll(static node => node.Role == AccessibleRole.Button);
                    var picked = index == UiLocator.EveryMatch || found.Count <= 1;
                    _ = UiTreeSearch.IsWithin(tree, nodes.Length - 1, 0, scratch);
                    return distinct && buttons && picked;
                },
                iter: FuzzCounts.Iterations);

    /// <summary>Makes a locator with no page, which a search does not need.</summary>
    /// <param name="scope">The locator it looks below, or <see langword="null"/>.</param>
    /// <param name="query">What it looks for.</param>
    /// <param name="index">Which match it names.</param>
    /// <returns>The locator.</returns>
    private static UiLocator Locator(UiLocator? scope, UiQuery query, int index) => new(null!, scope, query, index, TimeSpan.Zero);

    /// <summary>Makes a window with a group that holds a button and another group with a button, and a button beside them.</summary>
    /// <returns>The tree.</returns>
    private static ListedTree Tree() => new ListedTree { RootId = Application }
        .Add(Application, -1, AccessibleRole.Application, "App", Window)
        .Add(Window, Application, AccessibleRole.Window, MainWindow, Outer, Third)
        .Add(Outer, Window, AccessibleRole.Group, "Outer group", First, Inner)
        .Add(Inner, Outer, AccessibleRole.Group, "Inner group", Second)
        .Add(First, Outer, AccessibleRole.Button, "One")
        .Add(Second, Inner, AccessibleRole.Button, "Two")
        .Add(Third, Window, AccessibleRole.Button, "Three");
}
