// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that <see cref="MediaMailbox"/> tells the owner what the worker found, once for any number of events, and not after it is detached.</summary>
public sealed class MediaMailboxTests
{
    /// <summary>Verifies that several events before the owner runs become one telling of all of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Events_BeforeTheOwnerRuns_AreToldOnce()
    {
        var told = new List<MediaEvents>();
        var context = new QueuedContext();
        var mailbox = new MediaMailbox(context, told.Add);

        mailbox.Waiting(true);
        mailbox.Resized();
        mailbox.Ended();
        context.RunAll();

        await Assert.That(told).IsEquivalentTo([MediaEvents.Buffering | MediaEvents.Resized | MediaEvents.Ended]);
        await Assert.That(context.Posts).IsEqualTo(1);
    }

    /// <summary>Verifies that something told after the owner moved on is dropped, whether it was posted before or after.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Detach_DropsWhatWasPostedAndWhatComesAfter()
    {
        var told = new List<MediaEvents>();
        var context = new QueuedContext();
        var mailbox = new MediaMailbox(context, told.Add);

        mailbox.Resized();
        mailbox.Detach();
        mailbox.Ended();
        context.RunAll();

        await Assert.That(told).IsEmpty();
    }

    /// <summary>Verifies that a mailbox with no context tells the owner at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoContext_TellsAtOnce()
    {
        var told = new List<MediaEvents>();
        var mailbox = new MediaMailbox(null, told.Add);

        mailbox.Resized();

        await Assert.That(told).IsEquivalentTo([MediaEvents.Resized]);
    }

    /// <summary>A context that holds what is posted until the test runs it. Derives from <see cref="SynchronizationContext"/>, which .NET asks of a context.</summary>
    [DebuggerDisplay("QueuedContext: {Posts} posts")]
    private sealed class QueuedContext : SynchronizationContext
    {
        /// <summary>The posts that have not run.</summary>
        private readonly Queue<Held> _queue = [];

        /// <summary>Gets how many posts were made.</summary>
        internal int Posts { get; private set; }

        /// <inheritdoc/>
        public override void Post(SendOrPostCallback d, object? state)
        {
            Posts++;
            _queue.Enqueue(new(d, state));
        }

        /// <summary>Runs every post that waits.</summary>
        internal void RunAll()
        {
            while (_queue.TryDequeue(out var post))
            {
                post.Callback(post.State);
            }
        }

        /// <summary>A post that waits to run.</summary>
        /// <param name="Callback">What to run.</param>
        /// <param name="State">What it is given.</param>
        private sealed record Held(SendOrPostCallback Callback, object? State);
    }
}
