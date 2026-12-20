// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Concurrency;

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
        var mailbox = new MediaMailbox(new ContextSequencer(context), told.Add);

        mailbox.Waiting(true);
        mailbox.Resized();
        mailbox.Ended();
        var posted = context.Waiting;
        context.Run();

        await Assert.That(told).IsEquivalentTo([MediaEvents.Buffering | MediaEvents.Resized | MediaEvents.Ended]);
        await Assert.That(posted).IsEqualTo(1);
    }

    /// <summary>Verifies that something told after the owner moved on is dropped, whether it was posted before or after.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Detach_DropsWhatWasPostedAndWhatComesAfter()
    {
        var told = new List<MediaEvents>();
        var context = new QueuedContext();
        var mailbox = new MediaMailbox(new ContextSequencer(context), told.Add);

        mailbox.Resized();
        mailbox.Detach();
        mailbox.Ended();
        context.Run();

        await Assert.That(told).IsEmpty();
    }

    /// <summary>Verifies that a mailbox on the immediate sequencer tells the owner at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ImmediateSequencer_TellsAtOnce()
    {
        var told = new List<MediaEvents>();
        var mailbox = new MediaMailbox(ImmediateSequencer.Instance, told.Add);

        mailbox.Resized();

        await Assert.That(told).IsEquivalentTo([MediaEvents.Resized]);
    }

    /// <summary>Verifies that a mailbox needs a sequencer and something to tell.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_WithoutWhatItNeeds_Throws()
    {
        await Assert.That(static () => new MediaMailbox(null!, static _ => { })).Throws<ArgumentNullException>();
        await Assert.That(static () => new MediaMailbox(ImmediateSequencer.Instance, null!)).Throws<ArgumentNullException>();
    }
}
