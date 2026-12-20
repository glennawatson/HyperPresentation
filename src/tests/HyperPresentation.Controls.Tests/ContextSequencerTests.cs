// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that <see cref="ContextSequencer"/> knows its thread and runs work in its context.</summary>
public sealed class ContextSequencerTests
{
    /// <summary>What a scheduled item notes when it runs.</summary>
    private const string Work = "work";

    /// <summary>The longest a test waits for work from another thread.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromSeconds(30);

    /// <summary>How long work that is due later waits.</summary>
    private static readonly TimeSpan Later = TimeSpan.FromMilliseconds(5);

    /// <summary>Verifies a sequencer needs a context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoContext_IsRefused() => await Assert.That(static () => new ContextSequencer(null!)).Throws<ArgumentNullException>();

    /// <summary>Verifies a thread with no context has no sequencer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Current_WithoutAContext_IsNull() => await Assert.That(CurrentOn(null)).IsNull();

    /// <summary>Verifies every read on a window's thread gives the one sequencer of that window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Current_OnAWindowsThread_IsTheWindows()
    {
        using var window = new FakeWindow(1, 1);
        var context = new WindowSynchronizationContext(window);

        await Assert.That(CurrentOn(context)).IsSameReferenceAs(context.Sequencer);
    }

    /// <summary>Verifies a thread with another kind of context gets a sequencer that posts to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Current_InAnotherContext_PostsToIt()
    {
        var context = new QueuedContext();
        var ran = new List<string>();

        var sequencer = CurrentOn(context)!;
        _ = sequencer.Schedule(ran, static done => done.Add(Work));
        var before = ran.Count;
        context.Run();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(ran).IsEquivalentTo([Work]);
    }

    /// <summary>Verifies a window's sequencer has access only on the thread that pumps the window, whichever context is current.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckAccess_OfAWindow_IsItsThread()
    {
        using var window = new FakeWindow(1, 1);
        var sequencer = new WindowSynchronizationContext(window).Sequencer;
        var elsewhere = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var here = sequencer.CheckAccess();
        new Thread(() => elsewhere.SetResult(sequencer.CheckAccess())).Start();

        await Assert.That(here).IsTrue();
        await Assert.That(await elsewhere.Task.WaitAsync(Longest)).IsFalse();
    }

    /// <summary>Verifies a sequencer of another kind of context has access only while that context is current.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckAccess_OfAnotherContext_IsWhileItIsCurrent()
    {
        var context = new QueuedContext();
        var sequencer = new ContextSequencer(context);

        await Assert.That(In(context, sequencer.CheckAccess)).IsTrue();
        await Assert.That(In(new QueuedContext(), sequencer.CheckAccess)).IsFalse();
    }

    /// <summary>Verifies work that is due later is posted to the context once it is due.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaterWork_IsPostedWhenDue()
    {
        using var window = new FakeWindow(1, 1);
        var context = new WindowSynchronizationContext(window);
        var ran = new List<string>();

        _ = context.Sequencer.Schedule(ran, Later, static done => done.Add(Work));
        await Assert.That(() => context.Waiting).Eventually(static waiting => waiting.IsEqualTo(1), Longest);
        var before = ran.Count;
        _ = context.Drain();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(ran).IsEquivalentTo([Work]);
    }

    /// <summary>Verifies the clock goes on from what it last gave.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clock_GoesForward()
    {
        var sequencer = new ContextSequencer(new QueuedContext());
        var start = sequencer.Timestamp;
        var now = sequencer.Now;

        await Assert.That(sequencer.Timestamp).IsGreaterThanOrEqualTo(start);
        await Assert.That(sequencer.Now).IsGreaterThanOrEqualTo(now);
    }

    /// <summary>Reads the current sequencer with a context in place.</summary>
    /// <param name="context">The context, or null for none.</param>
    /// <returns>The sequencer.</returns>
    private static ContextSequencer? CurrentOn(SynchronizationContext? context) => In(context, static () => ContextSequencer.Current);

    /// <summary>Runs something with a context in place, and puts back the one that was there.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="context">The context, or null for none.</param>
    /// <param name="read">What to run.</param>
    /// <returns>The result.</returns>
    private static T In<T>(SynchronizationContext? context, Func<T> read)
    {
        var before = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            return read();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(before);
        }
    }
}
