// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Items;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Core.Tests.Items;

/// <summary>Checks items an observable gives one at a time.</summary>
public sealed class LazyItemsFromObservableTests
{
    /// <summary>The first item.</summary>
    private const string First = "First";

    /// <summary>The second item.</summary>
    private const string Second = "Second";

    /// <summary>The items a fast source gives.</summary>
    private const int Many = 10_000;

    /// <summary>Verifies that it subscribes when first asked, and adds what a fast source gives in far fewer batches on the window's thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_AreAddedInBatchesOnTheWindowsThread()
    {
        using var source = new Signal<int>();
        using var items = new LazyItems<int>(source);
        var context = new QueuedContext();
        var batches = 0;
        items.CollectionChanged += (_, _) => batches++;

        source.OnNext(-1);
        context.RunOnly(items.LoadMore);
        await Task.Run(() =>
        {
            for (var i = 0; i < Many; i++)
            {
                source.OnNext(i);
            }

            source.OnCompleted();
        });
        var before = items.Count;
        var isLoading = items.IsLoading;
        context.Run();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(isLoading).IsTrue();
        await Assert.That(items.SequenceEqual(Enumerable.Range(0, Many))).IsTrue();
        await Assert.That(batches).IsLessThan(Many);
        await Assert.That(items.IsLoading).IsFalse();
        await Assert.That(items.HasMore).IsFalse();
    }

    /// <summary>Verifies that items show while their source is still open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_ShowBeforeTheSourceEnds()
    {
        using var source = new Signal<string>();
        using var items = new LazyItems<string>(source);
        var context = new QueuedContext();

        context.RunOnly(items.LoadMore);
        source.OnNext(First);
        await Assert.That(() =>
        {
            context.Run();
            return items.Count;
        }).WaitsFor(static count => count.IsEqualTo(1), TimeSpan.FromMinutes(1));

        await Assert.That(items[0]).IsEqualTo(First);
        await Assert.That(items.IsLoading).IsTrue();
    }

    /// <summary>Verifies that a failure straight after an item keeps the item and says why, on the window's thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_InTheMiddleOfABatch_KeepsTheBatch()
    {
        using var source = new Signal<string>();
        using var items = new LazyItems<string>(source);
        var context = new QueuedContext();
        var failure = new InvalidDataException("The line dropped.");

        context.RunOnly(items.LoadMore);
        source.OnNext(First);
        source.OnNext(Second);
        source.OnError(failure);
        context.Run();

        await Assert.That(string.Join(' ', items)).IsEqualTo($"{First} {Second}");
        await Assert.That(items.Error).IsSameReferenceAs(failure);
        await Assert.That(items.IsLoading).IsFalse();
    }

    /// <summary>Verifies that without a window's thread each item is added as it arrives, and a failure keeps them and says why.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Failure_KeepsWhatArrived()
    {
        using var source = new Signal<string>();
        using var items = new LazyItems<string>(source);
        var failure = new InvalidDataException("The line dropped.");

        await items.LoadMoreAsync();
        await items.LoadMoreAsync();
        source.OnNext(First);
        var one = items.Count;
        source.OnError(failure);

        await Assert.That(one).IsEqualTo(1);
        await Assert.That(items.Count).IsEqualTo(1);
        await Assert.That(items.Error).IsSameReferenceAs(failure);
        await Assert.That(items.IsLoading).IsFalse();
    }

    /// <summary>Verifies that nothing is added once it is disposed, not even what was on its way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Disposal_DropsWhatIsOnItsWay()
    {
        using var source = new Signal<string>();
        var items = new LazyItems<string>(source);
        var context = new QueuedContext();

        context.RunOnly(items.LoadMore);
        source.OnNext(First);
        items.Dispose();
        items.Dispose();
        context.Run();
        source.OnNext(Second);
        await items.LoadMoreAsync();
        context.Run();

        await Assert.That(items.Count).IsEqualTo(0);
        await Assert.That(items.IsLoading).IsFalse();
        await Assert.That(source.HasObservers).IsFalse();
    }
}
