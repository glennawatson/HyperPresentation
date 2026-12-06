// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the request queue hands back entries lowest stamp first and grows past its first size.</summary>
public sealed class RequestQueueTests
{
    /// <summary>The entries of the growth test, more than the queue starts with.</summary>
    private const int Entries = 40;

    /// <summary>A step coprime to the entry count, so stamps arrive out of order.</summary>
    private const int Step = 7;

    /// <summary>Verifies that an empty queue gives nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryDequeue_OnAnEmptyQueue_GivesNothing()
    {
        var queue = new RequestQueue();

        var taken = queue.TryDequeue(out var item);

        await Assert.That(taken).IsFalse();
        await Assert.That(item.Stamp).IsEqualTo(0);
        await Assert.That(queue.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that entries come back in stamp order whatever order they went in, including after the queue grows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Entries_ComeBackInStampOrder()
    {
        var queue = new RequestQueue();
        for (var i = 0; i < Entries; i++)
        {
            queue.Enqueue(new(default, (i * Step) % Entries));
        }

        var counted = queue.Count;
        var order = new List<long>();
        while (queue.TryDequeue(out var item))
        {
            order.Add(item.Stamp);
        }

        await Assert.That(counted).IsEqualTo(Entries);
        await Assert.That(order.Count).IsEqualTo(Entries);
        await Assert.That(order.SequenceEqual(Enumerable.Range(0, Entries).Select(static stamp => (long)stamp))).IsTrue();
        await Assert.That(queue.Count).IsEqualTo(0);
    }
}
