// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Items;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that lists read only what the person looks at, and load the rest as they near the end.</summary>
public sealed class LazyListTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 300;

    /// <summary>The items read at a time.</summary>
    private const int Page = 30;

    /// <summary>The side of a tile's picture.</summary>
    private const int TileSide = 40;

    /// <summary>Notches of the wheel that reach any end.</summary>
    private const int FarDown = -1000;

    /// <summary>The length of a long list.</summary>
    private const int Many = 100_000;

    /// <summary>Verifies that an endless source fills the view, then gives a page each time the person reaches the end and none while they read.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(nameof(ListView))]
    [Arguments(nameof(Table))]
    [Arguments(nameof(TileView))]
    public async Task EndlessSource_LoadsAsThePersonScrolls(string kind)
    {
        var read = new List<int>();
        var source = new LazyItems<string>((skip, take, _) => Names(skip, take, read), Page);
        var element = ScrolledElements.Make(kind);
        using var driver = new ElementDriver(element, Side, Side);
        using var items = Bind(element, Signal.Return<IEnumerable<string?>?>(source));
        Settle(driver);
        var first = items.Count;
        Settle(driver);
        var still = items.Count;

        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(FarDown);
        Settle(driver);

        await Assert.That(first % Page).IsEqualTo(0);
        await Assert.That(first).IsLessThan(Page * Page);
        await Assert.That(still).IsEqualTo(first);
        await Assert.That(items.Count).IsGreaterThan(first);
        await Assert.That(items.Count).IsLessThan(first + (Page * Page));
        await Assert.That(read.Distinct().Count()).IsEqualTo(read.Count);
        await Assert.That(ScrolledElements.ScrollOf(element)).IsGreaterThan(0);
        source.Dispose();
    }

    /// <summary>Verifies that only the rows looked at read their item, so a long list costs no more than what shows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LongList_ReadsOnlyTheRowsInView()
    {
        var read = 0;
        var names = new ObservableCollection<string>(Enumerable.Range(0, Many).Select(Name));
        var list = new ListView { Grow = 1 };
        using var driver = new ElementDriver(list, Side, Side);
        using var items = ItemLists.Bind(list, Signal.Return<IEnumerable<string?>?>(names), item => Count(item, ref read), Throw);

        driver.Paint();
        var shown = read;
        driver.Paint();
        driver.Paint();
        var again = read;
        names.Add(Name(Many));
        driver.Paint();

        await Assert.That(shown).IsGreaterThan(0);
        await Assert.That(shown).IsLessThan(Page);
        await Assert.That(again).IsEqualTo(shown);
        await Assert.That(read).IsEqualTo(shown);
        await Assert.That(list.Items.Count).IsEqualTo(Many + 1);
        await Assert.That(list.Items[Many]).IsEqualTo(Name(Many));
    }

    /// <summary>Verifies that a list of known length shows its full length at once, reads the page it is scrolled to, and shows it once it is here.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ListOfKnownLength_ReadsThePageScrolledTo()
    {
        var read = new List<int>();
        var context = new QueuedContext();
        using var source = new VirtualItems<string>(Many, (skip, take, _) => Names(skip, take, read), Page);
        var list = new ListView { Grow = 1 };
        using var driver = new ElementDriver(list, Side, Side);
        using var items = ItemLists.Bind(list, Signal.Return<IEnumerable<string?>?>(source), static item => item, Throw);
        context.Run(driver.Paint);
        read.Clear();

        list.SelectedIndex = Many - 1;
        context.Run(driver.Paint);
        var arrived = list.Items[Many - 1];
        items.Select(Name(Many - 1));

        await Assert.That(list.Items.Count).IsEqualTo(Many);
        await Assert.That(read.Min()).IsGreaterThan(Many - Page - Page);
        await Assert.That(read.Count).IsLessThanOrEqualTo(1 + 1);
        await Assert.That(arrived).IsEqualTo(Name(Many - 1));
        await Assert.That(list.SelectedIndex).IsEqualTo(Many - 1);
    }

    /// <summary>Verifies that items an observable gives are added as they arrive, and one to keep selected is selected when it comes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemsAsTheyArrive_AreAddedAndSelected()
    {
        using var found = new Signal<string>();
        using var searches = new BehaviorSignal<IObservable<string>?>(found);
        using var list = new ListView();
        var failures = new List<Exception>();
        using var items = ItemLists.Bind(list, ItemSources.Arriving(searches), static item => item, failures.Add);

        items.Select(Name(1));
        found.OnNext(Name(0));
        var before = list.SelectedIndex;
        found.OnNext(Name(1));
        var chosen = list.SelectedIndex;
        found.OnNext(Name(Page));
        var kept = list.SelectedIndex;
        found.OnError(new InvalidDataException("The line dropped."));
        var count = list.Items.Count;
        searches.OnNext(null);

        await Assert.That(before).IsEqualTo(-1);
        await Assert.That(chosen).IsEqualTo(1);
        await Assert.That(kept).IsEqualTo(1);
        await Assert.That(count).IsEqualTo(1 + 1 + 1);
        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(list.Items.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a new source ends the one before it, as does letting the list go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReplacedSource_IsEnded()
    {
        using var first = new Signal<string>();
        using var second = new Signal<string>();
        using var searches = new BehaviorSignal<IObservable<string>?>(first);
        using var list = new ListView();
        var items = ItemLists.Bind(list, ItemSources.Arriving(searches), static item => item, Throw);

        var started = first.HasObservers;
        searches.OnNext(second);
        var left = first.HasObservers;
        var followed = second.HasObservers;
        items.Dispose();

        await Assert.That(started).IsTrue();
        await Assert.That(left).IsFalse();
        await Assert.That(followed).IsTrue();
        await Assert.That(second.HasObservers).IsFalse();
    }

    /// <summary>Verifies that a view told of its own end adds to a plain collection, starting with an empty one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndNeared_LetsAnAppAddMoreItself()
    {
        var names = new ObservableCollection<string>();
        var list = new ListView { Grow = 1, LoadAheadRows = 1 };
        var told = new List<int>();
        using var driver = new ElementDriver(list, Side, Side);
        using var items = ItemLists.Bind(list, Signal.Return<IEnumerable<string?>?>(names), static item => item, Throw);
        using var following = list.EndNeared.SubscribeSafe(
            count =>
            {
                told.Add(count);
                for (var i = 0; i < Page && count < Page; i++)
                {
                    names.Add(Name(count + i));
                }
            },
            Throw);

        Settle(driver);
        var first = told.ToArray();
        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(FarDown);
        Settle(driver);
        _ = driver.Wheel(-FarDown);
        Settle(driver);
        _ = driver.Wheel(FarDown);
        Settle(driver);

        await Assert.That(first).IsEquivalentTo([0]);
        await Assert.That(told).IsEquivalentTo([0, Page, Page]);
    }

    /// <summary>Verifies that something that listens after the end came near still hears of it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndNeared_ReachesALateListener()
    {
        var list = new ListView { Items = [Name(0)], Grow = 1 };
        var told = new List<int>();
        using var driver = new ElementDriver(list, Side, Side);

        Settle(driver);
        using var following = list.EndNeared.SubscribeSafe(told.Add, Throw);
        Settle(driver);

        await Assert.That(told).IsEquivalentTo([1]);
    }

    /// <summary>Verifies that the open list of a combo box loads more as it is scrolled, and is measured by its first items.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenComboBox_LoadsAsItIsScrolled()
    {
        var read = new List<int>();
        using var source = new LazyItems<string>((skip, take, _) => Names(skip, take, read), Page);
        var combo = new ComboBox();
        using var driver = new ElementDriver(combo, Side, Side);
        using var items = ItemLists.Bind(combo, Signal.Return<IEnumerable<string?>?>(source), static item => item, Throw);
        Settle(driver);
        var closed = items.Count;

        driver.Click(combo);
        Settle(driver);
        _ = driver.Key(Core.Input.Key.End);
        Settle(driver);

        await Assert.That(closed).IsEqualTo(Page);
        await Assert.That(items.Count).IsGreaterThan(Page);
        await Assert.That(items.Count).IsLessThan(Page * Page);
    }

    /// <summary>Verifies that the list of WinForms is followed: what is added, changed, moved and removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BindingList_IsFollowed()
    {
        var names = new BindingList<string> { "One", "Two" };
        using var list = new ListView();
        var items = ItemLists.Bind(list, Signal.Return<IEnumerable<string?>?>(names), static item => item, Throw);

        items.Select("Two");
        names.Add("Three");
        var added = string.Join(' ', list.Items);
        names[0] = "First";
        var changed = string.Join(' ', list.Items);
        names.RemoveAt(0);
        var removed = string.Join(' ', list.Items);
        var selected = list.SelectedIndex;
        names.ResetBindings();
        items.Dispose();
        names.Add("Four");

        await Assert.That(added).IsEqualTo("One Two Three");
        await Assert.That(changed).IsEqualTo("First Two Three");
        await Assert.That(removed).IsEqualTo("Two Three");
        await Assert.That(selected).IsEqualTo(0);
        await Assert.That(list.Items.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that an item that cannot be shown is told of once and shows as an empty row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemThatCannotBeShown_IsToldOfOnce()
    {
        var failures = new List<Exception>();
        var table = new Table { Columns = ["Name"], Grow = 1 };
        using var driver = new ElementDriver(table, Side, Side);
        using var items = ItemLists.Bind(table, Signal.Return<IEnumerable<string?>?>(["One", "Two"]), Cells, failures.Add);

        driver.Paint();
        driver.Paint();

        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(table.Rows[0].Count).IsEqualTo(0);
        await Assert.That(table.Rows[1][0]).IsEqualTo("Two");

        static IReadOnlyList<string> Cells(string item) => item == "One" ? throw new InvalidDataException(item) : [item];
    }

    /// <summary>Verifies that views of items are made a page at a time as the person scrolls to the end of those there are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ItemViews_AreMadeAsThePersonScrolls()
    {
        var read = new List<int>();
        using var source = new LazyItems<string>((skip, take, _) => Names(skip, take, read), Page);
        var column = new Column();
        var scroll = new ScrollView { Grow = 1 };
        scroll.Add(column);
        using var driver = new ElementDriver(scroll, Side, Side);
        var ends = new List<int>();
        using var following = scroll.EndNeared.SubscribeSafe(ends.Add, Throw);
        using var views = ItemViews.Bind(column, Signal.Return<IEnumerable<string?>?>(source), static item => new BoundView(new Button { Text = item }, new MultipleDisposable()), Throw);
        Settle(driver);
        var first = views.Count;

        _ = driver.Move(Side >> 1, Side >> 1);
        _ = driver.Wheel(FarDown);
        Settle(driver);
        var more = views.Count;
        views.Reset(null);
        Settle(driver);

        await Assert.That(first).IsGreaterThanOrEqualTo(Page);
        await Assert.That(first).IsLessThan(Page * Page);
        await Assert.That(more).IsGreaterThan(first);
        await Assert.That(ends.Count).IsGreaterThan(0);
        await Assert.That(views.Count).IsEqualTo(0);
        await Assert.That(source.HasMore).IsTrue();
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

    /// <summary>Binds names to a control that shows rows.</summary>
    /// <param name="element">The control.</param>
    /// <param name="sources">The names.</param>
    /// <returns>The rows.</returns>
    private static ItemList<string> Bind(IElement element, IObservable<IEnumerable<string?>?> sources)
    {
        switch (element)
        {
            case Table table:
            {
                return ItemLists.Bind(table, sources, static item => [item], Throw);
            }

            case TileView tiles:
            {
                tiles.TileSize = TileSide;
                return ItemLists.Bind(tiles, sources, static item => new Tile(item, null), Throw);
            }

            default:
            {
                return ItemLists.Bind((ITextRows)element, sources, static item => item, Throw);
            }
        }
    }

    /// <summary>Reads a page of names at once.</summary>
    /// <param name="skip">The first.</param>
    /// <param name="take">How many.</param>
    /// <param name="read">Takes where each page starts.</param>
    /// <returns>The names.</returns>
    private static ValueTask<IReadOnlyList<string>> Names(int skip, int take, List<int> read)
    {
        read.Add(skip);
        return new([.. Enumerable.Range(skip, take).Select(Name)]);
    }

    /// <summary>Gets an item's text, counting each time.</summary>
    /// <param name="item">The item.</param>
    /// <param name="read">The count.</param>
    /// <returns>The text.</returns>
    private static string Count(string item, ref int read)
    {
        read++;
        return item;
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
