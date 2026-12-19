// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the open rows of a bound tree stay in step with the items they show, both ways.</summary>
public sealed class ItemExpansionTests
{
    /// <summary>The name of an item under another.</summary>
    private const string Inner = "Inside";

    /// <summary>Verifies rows open as their items say, follow an item's change, and tell the item when the user opens or closes one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenRows_FollowTheirItems()
    {
        var chapter = new Chapter("One", new Chapter(Inner)) { IsExpanded = true };
        var closed = new Chapter("Two", new Chapter("Hidden"));
        using var view = new TreeView();
        using var rows = Bind(view, Signal.Return<IEnumerable<Chapter?>?>([chapter, closed]));
        using var following = Follow(rows, view);
        var atFirst = view.RowCount;
        closed.IsExpanded = true;
        var opened = view.RowCount;
        closed.Rename();
        view.Expand(rows.NodeOf(chapter)!, false);

        await Assert.That(atFirst).IsEqualTo(1 + 1 + 1);
        await Assert.That(opened).IsEqualTo(atFirst + 1);
        await Assert.That(view.RowCount).IsEqualTo(atFirst);
        await Assert.That(chapter.IsExpanded).IsFalse();
    }

    /// <summary>Verifies a new set of items opens by its own state, the items before it are let go of, and an ended follow changes nothing more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewItems_OpenByTheirOwnState()
    {
        var old = new Chapter("Old", new Chapter(Inner));
        var fresh = new Chapter("Fresh", new Chapter(Inner)) { IsExpanded = true };
        using var view = new TreeView();
        using var sources = new Signal<IEnumerable<Chapter?>?>();
        using var rows = Bind(view, sources);
        sources.OnNext([old]);
        var first = Follow(rows, view);
        var second = Follow(rows, view);
        sources.OnNext([fresh]);
        var shown = view.RowCount;
        var watchedOld = old.IsWatched;
        var watchedFresh = fresh.IsWatched;
        second.Dispose();
        first.Dispose();
        fresh.IsExpanded = false;

        await Assert.That(shown).IsEqualTo(1 + 1);
        await Assert.That(watchedOld).IsFalse();
        await Assert.That(watchedFresh).IsTrue();
        await Assert.That(fresh.IsWatched).IsFalse();
        await Assert.That(view.RowCount).IsEqualTo(shown);
    }

    /// <summary>Verifies choosing an item opens the rows above it, and new items do not open again what the user closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChosenItem_IsShown()
    {
        var deep = new Chapter("Deep");
        var inner = new Chapter(Inner, deep);
        var top = new Chapter("Top", inner);
        using var view = new TreeView();
        using var sources = new Signal<IEnumerable<Chapter?>?>();
        using var rows = Bind(view, sources);
        using var following = Follow(rows, view);
        sources.OnNext([top]);
        rows.Select(deep);
        var shown = view.RowCount;
        var current = rows.ItemOf(view.SelectedNode);
        var told = top.IsExpanded && inner.IsExpanded;
        view.Expand(rows.NodeOf(top)!, false);
        sources.OnNext([top]);
        var after = view.RowCount;
        rows.Select(null);

        await Assert.That(shown).IsEqualTo(1 + 1 + 1);
        await Assert.That(current).IsSameReferenceAs(deep);
        await Assert.That(told).IsTrue();
        await Assert.That(after).IsEqualTo(1);
        await Assert.That(view.SelectedNode).IsNull();
    }

    /// <summary>Verifies a member that cannot be written only opens rows, and items that report nothing are read once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FixedMember_IsReadButNeverWritten()
    {
        using var view = new TreeView();
        using var rows = ItemTrees.Bind(
            view,
            Signal.Return<IEnumerable<string?>?>(["top"]),
            static item => item,
            static item => item == "top" ? ["under"] : null,
            static _ => { });
        using var following = rows.FollowExpansion(view, nameof(string.Length), static _ => true, null, static _ => { });
        var open = view.RowCount;
        view.Expand(view.Roots[0], false);

        await Assert.That(open).IsEqualTo(1 + 1);
        await Assert.That(view.RowCount).IsEqualTo(1);
    }

    /// <summary>Fills a tree with chapters.</summary>
    /// <param name="view">The tree.</param>
    /// <param name="sources">The chapters at the top.</param>
    /// <returns>The rows.</returns>
    private static ItemTree<Chapter> Bind(TreeView view, IObservable<IEnumerable<Chapter?>?> sources) =>
        ItemTrees.Bind(view, sources, static item => item.Name, static item => item.Parts, static _ => { });

    /// <summary>Keeps a tree's open rows in step with its chapters.</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="view">The tree.</param>
    /// <returns>The subscription.</returns>
    private static IDisposable Follow(ItemTree<Chapter> rows, TreeView view) =>
        rows.FollowExpansion(view, nameof(Chapter.IsExpanded), static item => item.IsExpanded, static (item, open) => item.IsExpanded = open, static _ => { });

    /// <summary>An item that says whether it is open.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="parts">The items under it.</param>
    private sealed class Chapter(string name, params Chapter[] parts) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the items under it.</summary>
        public Chapter[] Parts { get; } = parts;

        /// <summary>Gets a value indicating whether anything follows its changes.</summary>
        public bool IsWatched => PropertyChanged is not null;

        /// <summary>Gets or sets a value indicating whether it is open.</summary>
        public bool IsExpanded
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(IsExpanded)));
            }
        }

        /// <summary>Reports a change of its name, which is no reason to open or close it.</summary>
        public void Rename() => PropertyChanged?.Invoke(this, new(nameof(Name)));
    }
}
