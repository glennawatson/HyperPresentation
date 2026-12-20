// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Items;

namespace HyperPresentation.Core.Tests.Items;

/// <summary>Checks items read a page at a time.</summary>
public sealed class LazyItemsTests
{
    /// <summary>The items read at a time.</summary>
    private const int Page = 4;

    /// <summary>How many items a source that ends has.</summary>
    private const int Few = 6;

    /// <summary>Verifies that nothing is read before it is asked for, an endless source gives a page at a time, and each page is told once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndlessSequence_GivesAPageAtATime()
    {
        var read = new List<int>();
        using var items = new LazyItems<int>(Count(int.MaxValue, read), Page);
        var changes = new List<int>();
        items.CollectionChanged += (_, change) => changes.Add(change.NewItems!.Count);

        var before = read.Count;
        await items.LoadMoreAsync();
        var first = items.ToArray();
        await items.LoadMoreAsync();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(first.SequenceEqual(Enumerable.Range(0, Page))).IsTrue();
        await Assert.That(items.Count).IsEqualTo(Page + Page);
        await Assert.That(read.Count).IsEqualTo(Page + Page);
        await Assert.That(changes).IsEquivalentTo([Page, Page]);
        await Assert.That(items.HasMore).IsTrue();
        await Assert.That(items.IsLoading).IsFalse();
        await Assert.That(items.IndexOf(Page)).IsEqualTo(Page);
    }

    /// <summary>Verifies that a source that ends leaves nothing more to ask for, and asking again reads nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SequenceThatEnds_HasNoMore()
    {
        var read = new List<int>();
        using var items = new LazyItems<int>(Count(Few, read));
        var told = new List<string?>();
        items.PropertyChanged += (_, change) => told.Add(change.PropertyName);

        await items.LoadMoreAsync();
        await items.LoadMoreAsync();

        await Assert.That(items.Count).IsEqualTo(Few);
        await Assert.That(items.HasMore).IsFalse();
        await Assert.That(read.Count).IsEqualTo(Few);
        await Assert.That(string.Join(' ', told)).IsEqualTo("IsLoading HasMore Count IsLoading");
    }

    /// <summary>Verifies that a slow source's items show as each arrives, and asking meanwhile starts no second read.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SlowSequence_ShowsWhatHasArrived()
    {
        using var gate = new SemaphoreSlim(0);
        using var items = new LazyItems<int>(Wait(gate), Page);
        var arrived = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        items.CollectionChanged += (_, _) => arrived.TrySetResult();

        var loading = items.LoadMoreAsync();
        var same = ReferenceEquals(loading, items.LoadMoreAsync());
        _ = gate.Release();
        await arrived.Task;
        var one = items.Count;
        var isLoading = items.IsLoading;
        _ = gate.Release(Page);
        await loading;

        await Assert.That(same).IsTrue();
        await Assert.That(one).IsEqualTo(1);
        await Assert.That(isLoading).IsTrue();
        await Assert.That(items.Count).IsEqualTo(Page);
    }

    /// <summary>Verifies that a sequence that fails keeps what arrived and says why, with nothing to try again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedSequence_KeepsWhatArrived()
    {
        using var items = new LazyItems<int>(Fail());

        await items.LoadMoreAsync();

        await Assert.That(items.Count).IsEqualTo(0);
        await Assert.That(items.Error).IsTypeOf<InvalidDataException>();
        await Assert.That(items.HasMore).IsFalse();
        await Assert.That(items.IsLoading).IsFalse();
    }

    /// <summary>Verifies that pages are asked for from where the last ended, a failed page can be asked for again, and an empty one is the end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AskedPages_CanBeAskedForAgain()
    {
        var asked = new List<int>();
        var isDown = false;
        using var items = new LazyItems<int>(
            (skip, take, _) =>
            {
                asked.Add(skip);
                if (isDown)
                {
                    throw new HttpRequestException("The service is down.");
                }

                return ValueTask.FromResult<IReadOnlyList<int>>([.. Enumerable.Range(skip, Math.Min(take, Few - skip))]);
            },
            Page);

        await items.LoadMoreAsync();
        isDown = true;
        await items.LoadMoreAsync();
        var failure = items.Error;
        var mayRetry = items.HasMore;
        isDown = false;
        await items.LoadMoreAsync();

        await Assert.That(failure).IsTypeOf<HttpRequestException>();
        await Assert.That(mayRetry).IsTrue();
        await Assert.That(items.Error).IsNull();
        await Assert.That(items.SequenceEqual(Enumerable.Range(0, Few))).IsTrue();
        await Assert.That(items.HasMore).IsFalse();
        await Assert.That(asked).IsEquivalentTo([0, Page, Page, Few]);
    }

    /// <summary>Verifies that disposal ends the source, keeps what arrived and reports no failure.</summary>
    /// <param name="isReading">Whether a read is in progress.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Disposal_EndsTheSource(bool isReading)
    {
        using var gate = new SemaphoreSlim(isReading ? 0 : Page);
        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var items = new LazyItems<int>(Wait(gate, ended), Page);
        var loading = items.LoadMoreAsync();
        if (!isReading)
        {
            await loading;
        }

        items.Dispose();
        items.Dispose();
        await ended.Task;
        await loading;
        await items.LoadMoreAsync();

        await Assert.That(items.Error).IsNull();
        await Assert.That(items.HasMore).IsFalse();
        await Assert.That(items.Count).IsEqualTo(isReading ? 0 : Page);
    }

    /// <summary>Verifies that a page that arrives after the list was let go is dropped, though its source never heard that the read ended.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageAfterDisposal_IsDropped()
    {
        var page = new TaskCompletionSource<IReadOnlyList<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var items = new LazyItems<int>((_, _, _) => new(page.Task), Page);
        var loading = items.LoadMoreAsync();

        items.Dispose();
        page.SetResult([1]);
        await loading;

        await Assert.That(items.Count).IsEqualTo(0);
        await Assert.That(items.Error).IsNull();
        await Assert.That(items.IsLoading).IsFalse();
    }

    /// <summary>Verifies that a page of any read-only list is told as the items it holds, which a list on screen reads by place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageOfAnyReadOnlyList_IsTold()
    {
        using var items = new LazyItems<int>(static (skip, take, _) => ValueTask.FromResult<IReadOnlyList<int>>(new CountedPage(skip, take)), Page);
        var told = new List<int>();
        items.CollectionChanged += (_, change) => told.AddRange(change.NewItems!.Cast<int>());

        await items.LoadMoreAsync();
        var listed = new List<int>();
        foreach (var item in (IEnumerable)items)
        {
            listed.Add((int)item);
        }

        await Assert.That(told.SequenceEqual(Enumerable.Range(0, Page))).IsTrue();
        await Assert.That(listed.SequenceEqual(told)).IsTrue();
    }

    /// <summary>Verifies that pages of no items are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PageOfNothing_IsRefused()
    {
        await Assert.That(static () => new LazyItems<int>(Count(1, []), 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => new LazyItems<int>(static (_, _, _) => default, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Counts up.</summary>
    /// <param name="count">How many numbers.</param>
    /// <param name="read">Takes each number as it is read.</param>
    /// <returns>The numbers.</returns>
    private static async IAsyncEnumerable<int> Count(int count, List<int> read)
    {
        for (var i = 0; i < count; i++)
        {
            read.Add(i);
            await Task.CompletedTask;
            yield return i;
        }
    }

    /// <summary>Counts up for as long as something opens the gate.</summary>
    /// <param name="gate">The gate.</param>
    /// <param name="cancellationToken">Ends the counting.</param>
    /// <returns>The numbers.</returns>
    private static async IAsyncEnumerable<int> Wait(SemaphoreSlim gate, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < int.MaxValue; i++)
        {
            await gate.WaitAsync(cancellationToken);
            yield return i;
        }
    }

    /// <summary>Counts up for as long as something opens the gate, and says when it is ended.</summary>
    /// <param name="gate">The gate.</param>
    /// <param name="ended">Told when the counting ends.</param>
    /// <param name="cancellationToken">Ends the counting.</param>
    /// <returns>The numbers.</returns>
    private static async IAsyncEnumerable<int> Wait(SemaphoreSlim gate, TaskCompletionSource ended, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        try
        {
            await foreach (var number in Wait(gate, cancellationToken))
            {
                yield return number;
            }
        }
        finally
        {
            ended.SetResult();
        }
    }

    /// <summary>Fails before the first number.</summary>
    /// <returns>No numbers.</returns>
    /// <exception cref="InvalidDataException">Always.</exception>
    private static async IAsyncEnumerable<int> Fail()
    {
        await Task.Yield();
        if (Environment.ProcessId > 0)
        {
            throw new InvalidDataException("The file is damaged.");
        }

        yield return 0;
    }

    /// <summary>A page of numbers that is a read-only list and nothing more.</summary>
    /// <param name="First">The first number.</param>
    /// <param name="Count">How many numbers it has.</param>
    private sealed record CountedPage(int First, int Count) : IReadOnlyList<int>
    {
        /// <inheritdoc/>
        public int this[int index] => First + index;

        /// <inheritdoc/>
        public IEnumerator<int> GetEnumerator() => Enumerable.Range(First, Count).GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
