// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Specialized;
using System.Globalization;
using HyperPresentation.Core.Items;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Items;

/// <summary>Checks a list whose pages are read when they are looked at.</summary>
public sealed class VirtualItemsTests
{
    /// <summary>How many items there are.</summary>
    private const int Many = 1_000_000;

    /// <summary>The items read at a time.</summary>
    private const int Page = 10;

    /// <summary>An item far down the list.</summary>
    private const int Far = 500_003;

    /// <summary>Verifies that looking at an item reads its page alone, which is told once it is here, and walking the list reads nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LookingAtAnItem_ReadsItsPage()
    {
        var read = new List<int>();
        var context = new QueuedContext();
        using var items = new VirtualItems<string>(Many, Reader(read), Page);
        var changes = new List<int>();
        items.CollectionChanged += (_, change) => changes.Add(change.NewStartingIndex);
        var wasHere = true;

        context.Run(() => wasHere = items[Far] is not null);
        var after = items[Far];

        await Assert.That(wasHere).IsFalse();
        await Assert.That(after).IsEqualTo(Name(Far));
        await Assert.That(items.Count).IsEqualTo(Many);
        await Assert.That(read).IsEquivalentTo([Far / Page * Page]);
        await Assert.That(changes).IsEquivalentTo([Far / Page * Page]);
        await Assert.That(items.IndexOf(Name(Far))).IsEqualTo(Far);
        await Assert.That(items.IndexOf(Name(0))).IsEqualTo(-1);
        await Assert.That(items.Count(static item => item is not null)).IsEqualTo(Page);
        await Assert.That(read.Count).IsEqualTo(1);
        await Assert.That(items.HasMore).IsFalse();
        await Assert.That(items.IsLoading).IsFalse();
    }

    /// <summary>Verifies that only a few pages are read at once, so dragging the scroll bar past many does not read them all.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PagesPassed_AreNotAllRead()
    {
        var read = new List<int>();
        var context = new QueuedContext();
        using var items = new VirtualItems<string>(Many, Reader(read), Page);

        context.Run(() =>
        {
            for (var i = 0; i < Many / Page; i += Page)
            {
                _ = items[i];
            }
        });

        await Assert.That(read).IsEquivalentTo([0, Page]);
    }

    /// <summary>Verifies that a page that fails is told, not asked for again by itself, and read once the list is reloaded.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedPage_IsReadAfterReload()
    {
        var isDown = true;
        var asked = 0;
        var context = new QueuedContext();
        using var items = new VirtualItems<string>(
            Page,
            (skip, take, _) =>
            {
                asked++;
                return isDown ? throw new HttpRequestException("The service is down.") : Names(skip, take);
            });
        var resets = 0;
        items.CollectionChanged += (_, change) => resets += change.Action == NotifyCollectionChangedAction.Reset ? 1 : 0;

        context.Run(() => _ = items[0]);
        context.Run(() => _ = items[1]);
        var failure = items.Error;
        var tries = asked;
        isDown = false;
        items.Reload(Page + Page);
        context.Run(() => _ = items[Page]);

        await Assert.That(failure).IsTypeOf<HttpRequestException>();
        await Assert.That(tries).IsEqualTo(1);
        await Assert.That(items.Error).IsNull();
        await Assert.That(items.Count).IsEqualTo(Page + Page);
        await Assert.That(items[Page]).IsEqualTo(Name(Page));
        await Assert.That(resets).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a page still on its way when the list is reloaded or let go is dropped.</summary>
    /// <param name="isReload">Whether the list is reloaded rather than disposed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task PageOnItsWay_IsDropped(bool isReload)
    {
        var arriving = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var context = new QueuedContext();

        // Only the first read gives the page on its way. A later read never ends, so a page seen at the end can only be the one
        // that should have been dropped, and not a new read that a pool thread finished first.
        var never = new TaskCompletionSource<IReadOnlyList<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0;
        var items = new VirtualItems<string>(Page, (_, _, _) => new(Interlocked.Increment(ref reads) == 1 ? arriving.Task : never.Task));
        var replaced = 0;
        items.CollectionChanged += (_, change) => replaced += change.Action == NotifyCollectionChangedAction.Replace ? 1 : 0;

        context.Run(() => _ = items[0]);
        var wasLoading = items.IsLoading;
        if (isReload)
        {
            items.Reload(Page);
        }
        else
        {
            items.Dispose();
        }

        arriving.SetResult([Name(0)]);
        context.Run();

        await Assert.That(wasLoading).IsTrue();
        await Assert.That(replaced).IsEqualTo(0);
        await Assert.That(items[0]).IsNull();
        items.Dispose();
    }

    /// <summary>Reads names, noting where each page starts.</summary>
    /// <param name="read">Takes where each page starts.</param>
    /// <returns>The reader.</returns>
    private static Func<int, int, CancellationToken, ValueTask<IReadOnlyList<string>>> Reader(List<int> read) => (skip, take, _) =>
    {
        read.Add(skip);
        return Names(skip, take);
    };

    /// <summary>Gets the names of some items.</summary>
    /// <param name="skip">The first.</param>
    /// <param name="take">How many.</param>
    /// <returns>The names.</returns>
    private static ValueTask<IReadOnlyList<string>> Names(int skip, int take) => new([.. Enumerable.Range(skip, take).Select(Name)]);

    /// <summary>Gets an item's name.</summary>
    /// <param name="index">The item.</param>
    /// <returns>The name.</returns>
    private static string Name(int index) => index.ToString(CultureInfo.InvariantCulture);
}
