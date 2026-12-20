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

    /// <summary>Verifies that it subscribes when first asked, and adds what arrived in one batch on the window's thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Items_AreAddedInBatchesOnTheWindowsThread()
    {
        using var source = new Signal<string>();
        using var items = new LazyItems<string>(source);
        var context = new QueuedContext();
        var batches = new List<int>();
        items.CollectionChanged += (_, change) => batches.Add(change.NewItems!.Count);

        source.OnNext("Missed");
        context.RunOnly(items.LoadMore);
        await Task.Run(() =>
        {
            source.OnNext(First);
            source.OnNext(Second);
        });
        var before = items.Count;
        var posts = context.Waiting;
        context.Run();
        source.OnCompleted();
        var isLoading = items.IsLoading;
        context.Run();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(posts).IsEqualTo(1);
        await Assert.That(string.Join(' ', items)).IsEqualTo($"{First} {Second}");
        await Assert.That(batches).IsEquivalentTo([1 + 1]);
        await Assert.That(isLoading).IsTrue();
        await Assert.That(items.IsLoading).IsFalse();
        await Assert.That(items.HasMore).IsFalse();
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
