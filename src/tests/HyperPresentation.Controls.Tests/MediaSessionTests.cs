// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks <see cref="MediaSession"/>: its worker opens the media, plays commands one after another, loops and stops cleanly.</summary>
public sealed class MediaSessionTests
{
    /// <summary>The pictures of the test video.</summary>
    private const int Frames = 4;

    /// <summary>The seconds each picture of the test video is shown.</summary>
    private const double FrameSeconds = 0.02;

    /// <summary>Verifies that a session plays to the end, tells the owner once, and then takes a seek that shows the picture there.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_PlaysToTheEndThenSeeks(CancellationToken cancellationToken)
    {
        using var rig = Rig(cancellationToken);
        using var session = Start(rig, new(0, true, false));
        await WaitAsync(() => rig.Saw(MediaEvents.Ended), cancellationToken);
        var shown = rig.Requests;

        session.Seek(FrameSeconds, false);
        await WaitAsync(() => rig.Requests > shown, cancellationToken);

        await Assert.That(rig.CountOf(MediaEvents.Ended)).IsEqualTo(1);
        await Assert.That(session.Position).IsEqualTo(FrameSeconds);
    }

    /// <summary>Verifies that only media which ran out and does not loop is said to have ended, whatever command is waiting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task After_ALoop_NeverEnds()
    {
        using (Assert.Multiple())
        {
            await Assert.That(MediaOrder.After(true, true, true)).IsEqualTo(StretchEnd.Wait);
            await Assert.That(MediaOrder.After(true, true, false)).IsEqualTo(StretchEnd.StartOver);
            await Assert.That(MediaOrder.After(true, false, true)).IsEqualTo(StretchEnd.Ended);
            await Assert.That(MediaOrder.After(true, false, false)).IsEqualTo(StretchEnd.Ended);
            await Assert.That(MediaOrder.After(false, true, false)).IsEqualTo(StretchEnd.Wait);
            await Assert.That(MediaOrder.After(false, false, false)).IsEqualTo(StretchEnd.Wait);
        }
    }

    /// <summary>Verifies that pause and play commands stop and start the media, and that a loop starts the media again without ending.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_PauseThenPlay_AndLoop(CancellationToken cancellationToken)
    {
        using var rig = Rig(cancellationToken);
        rig.Controls.SetLoop(true);
        using var session = Start(rig, new(0, true, false));
        await WaitAsync(() => rig.Requests > Frames, cancellationToken);

        session.Pause();
        await WaitAsync(() => !rig.Clock.IsRunning, cancellationToken);
        var held = rig.Clock.IsRunning;
        rig.Controls.SetLoop(false);
        session.Play();
        await WaitAsync(() => rig.Saw(MediaEvents.Ended), cancellationToken);

        await Assert.That(held).IsFalse();
        await Assert.That(rig.CountOf(MediaEvents.Ended)).IsEqualTo(1);
    }

    /// <summary>Verifies that a pause that comes while the media waits for the next picture stops the wait and holds the clock.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_PauseDuringAWait_StopsTheWait(CancellationToken cancellationToken)
    {
        var container = FakeMediaContainer.Build(Frames, MediaRig.PatienceSeconds, false, cancellationToken);
        using var rig = new MediaRig(container, new FakeMediaPlatform(false, null), Acceleration.Auto, false, TimeProvider.System);
        using var session = Start(rig, new(0, true, false));
        await WaitAsync(() => rig.Requests > 0, cancellationToken);

        session.Pause();
        await WaitAsync(() => !rig.Clock.IsRunning, cancellationToken);

        await Assert.That(rig.Saw(MediaEvents.Failed)).IsFalse();
        await Assert.That(rig.Saw(MediaEvents.Ended)).IsFalse();
    }

    /// <summary>Verifies that a command that is already waiting when a stretch begins ends that stretch before it plays anything.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Session_CommandWaitingAtTheStart_EndsTheFirstStretch(CancellationToken cancellationToken)
    {
        using var rig = Rig(cancellationToken);
        var queued = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new MediaSession(
            () =>
            {
                // The worker opens the media on its own thread, so it waits for the command by checking a flag, which blocks nothing.
                _ = SpinWait.SpinUntil(() => queued.Task.IsCompleted, TimeSpan.FromSeconds(MediaRig.PatienceSeconds));
                return rig.HandToSession();
            },
            new(0, true, false),
            rig.Clock,
            rig.Controls,
            rig.Mailbox);
        session.Pause();
        queued.SetResult();

        session.Dispose();
        await session.Completion;

        await Assert.That(rig.Requests).IsEqualTo(0);
        await Assert.That(rig.Saw(MediaEvents.Failed)).IsFalse();
    }

    /// <summary>Verifies that disposing a session that waits for a command stops its worker and reports no failure.</summary>
    /// <param name="cancellationToken">Cancels the test.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhileWaiting_StopsWithoutAFailure(CancellationToken cancellationToken)
    {
        using var rig = Rig(cancellationToken);
        var session = Start(rig, new(0, true, false));
        await WaitAsync(() => rig.Saw(MediaEvents.Ended), cancellationToken);

        session.Dispose();
        session.Dispose();
        await session.Completion;

        await Assert.That(rig.Saw(MediaEvents.Failed)).IsFalse();
        await Assert.That(rig.Container.IsDisposed).IsTrue();
    }

    /// <summary>Verifies that media that fails to open is reported and leaves nothing to dispose.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_Fails_IsReported()
    {
        var told = new List<MediaEvents>();
        var mailbox = new MediaMailbox(ImmediateSequencer.Instance, told.Add);
        using var session = new MediaSession(static () => throw new InvalidDataException("No good."), new(0, true, false), new(TimeProvider.System), new(), mailbox);

        await session.Completion;

        await Assert.That(told).Contains(MediaEvents.Failed);
        await Assert.That(mailbox.Error).IsEqualTo("No good.");
    }

    /// <summary>Starts a session on the streams of a rig.</summary>
    /// <param name="rig">The rig.</param>
    /// <param name="first">What to do first.</param>
    /// <returns>The session.</returns>
    private static MediaSession Start(MediaRig rig, MediaRequest first)
    {
        var streams = rig.HandToSession();
        return new(() => streams, first, rig.Clock, rig.Controls, rig.Mailbox);
    }

    /// <summary>Makes a rig on a short silent video.</summary>
    /// <param name="cancellationToken">Cancels encoding.</param>
    /// <returns>The rig.</returns>
    private static MediaRig Rig(CancellationToken cancellationToken) =>
        new(FakeMediaContainer.Build(Frames, FrameSeconds, false, cancellationToken), new FakeMediaPlatform(false, null), Acceleration.Auto, false, TimeProvider.System);

    /// <summary>Waits for a condition the worker makes true.</summary>
    /// <param name="condition">What to wait for.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when the condition holds.</returns>
    private static async Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(MediaRig.PatienceSeconds));
        using var tick = new PeriodicTimer(TimeSpan.FromMilliseconds(1));
        while (!condition())
        {
            _ = await tick.WaitForNextTickAsync(limit.Token);
        }
    }
}
