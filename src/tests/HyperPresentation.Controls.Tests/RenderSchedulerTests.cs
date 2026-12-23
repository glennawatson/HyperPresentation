// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using Microsoft.Extensions.Logging;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using TUnit.Assertions.Enums;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the render scheduler: queueing, merging, ordering, dropping stale work, failures, preparation and shutdown.</summary>
public sealed class RenderSchedulerTests
{
    /// <summary>The scale key of the test tiles.</summary>
    private const int Scale = 3;

    /// <summary>The side of a test tile in pixels.</summary>
    private const int TileSide = 4;

    /// <summary>The second tile column.</summary>
    private const int ColumnTwo = 2;

    /// <summary>The third tile column.</summary>
    private const int ColumnThree = 3;

    /// <summary>The fourth tile column.</summary>
    private const int ColumnFour = 4;

    /// <summary>The sheets of a test source.</summary>
    private const int Sheets = 4;

    /// <summary>The render threads of the multi-thread test.</summary>
    private const int Workers = 3;

    /// <summary>The tiles of the multi-thread test.</summary>
    private const int ManyTiles = 12;

    /// <summary>A paper colour, as 0xRRGGBB.</summary>
    private const uint NightPaper = 0x202830;

    /// <summary>An ink colour, as 0xRRGGBB.</summary>
    private const uint NightInk = 0xE0D8C0;

    /// <summary>The beats a thing that must not happen is given to happen.</summary>
    private const int QuietBeats = 20;

    /// <summary>The longest a held surface waits, so a test that forgets to release it ends.</summary>
    private static readonly TimeSpan ReleaseLimit = TimeSpan.FromSeconds(20);

    /// <summary>Verifies that the constructors refuse no factory and no threads, and the default thread count suits the machine.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_ChecksItsArguments()
    {
        await Assert.That(static () => new RenderScheduler(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new RenderScheduler(new CpuSurfaceFactory(), AtRunTime.Value(0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(RenderScheduler.DefaultWorkers).IsBetween(1, ColumnFour);
    }

    /// <summary>Verifies that render loops that take turns, as a runtime with no threads needs, render every request and end when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TurnLoops_RenderAndEndWhenDisposed()
    {
        using var source = new ScriptedSource(Sheets);
        var scheduler = new RenderScheduler(new CpuSurfaceFactory(), Workers, RenderLoopKind.Turns);
        var client = new RenderClient();
        for (var column = 0; column < ManyTiles; column++)
        {
            _ = scheduler.Request(Ask(source, client, column, RenderPriority.Visible));
        }

        var tiles = await TakeAsync(scheduler, ManyTiles);
        var idle = await Condition.MetAsync(() => scheduler.IsIdle);
        scheduler.Dispose();

        await Assert.That(tiles.Length).IsEqualTo(ManyTiles);
        await Assert.That(PixelOf(tiles[0])).IsEqualTo(ScriptedSource.Ink);
        await Assert.That(idle).IsTrue();
    }

    /// <summary>Verifies that a visible request renders, announces itself, and is delivered with the pixels of its source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_RendersAndDelivers()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var completions = new int[1];
        var visibles = new int[1];
        using var done = scheduler.Completed.SubscribeSafe(_ => Interlocked.Increment(ref completions[0]));
        using var seen = scheduler.VisibleWorkRequested.SubscribeSafe(_ => Interlocked.Increment(ref visibles[0]));
        var request = Ask(source, client, 0, RenderPriority.Visible);

        var queued = scheduler.Request(request);
        var wasBusy = scheduler.HasVisibleWork;
        var tiles = await TakeAsync(scheduler, 1);

        // The render thread queues the tile first and announces it a moment later, so the announcement can still be on its way.
        var announced = await Condition.MetAsync(() => Volatile.Read(ref completions[0]) > 0);

        await Assert.That(queued).IsTrue();
        await Assert.That(wasBusy).IsTrue();
        await Assert.That(tiles.Length).IsEqualTo(1);
        await Assert.That(tiles[0].Key).IsEqualTo(request.Key);
        await Assert.That(PixelOf(tiles[0])).IsEqualTo(ScriptedSource.Ink);
        await Assert.That(scheduler.IsPending(request.Key)).IsFalse();
        await Assert.That(scheduler.IsIdle).IsTrue();
        await Assert.That(scheduler.HasVisibleWork).IsFalse();
        await Assert.That(announced).IsTrue();
        await Assert.That(visibles[0]).IsEqualTo(1);
        await Assert.That(scheduler.ShutdownToken.IsCancellationRequested).IsFalse();
    }

    /// <summary>Verifies that the tone of a request recolours the pixels.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_AppliesItsTone()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var tone = new SheetTone(NightPaper, NightInk);
        var expected = BitConverter.GetBytes(ScriptedSource.Ink);
        tone.Apply(expected);
        var request = Ask(source, client, 0, RenderPriority.Visible) with { Tone = tone };

        _ = scheduler.Request(request);
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(PixelOf(tiles[0])).IsEqualTo(BitConverter.ToUInt32(expected));
        await Assert.That(PixelOf(tiles[0])).IsNotEqualTo(ScriptedSource.Ink);
    }

    /// <summary>Verifies that only requests for what is on screen announce visible work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_AnnouncesVisibleWorkOnlyForVisiblePriorities()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var visibles = new int[1];
        using var seen = scheduler.VisibleWorkRequested.SubscribeSafe(_ => Interlocked.Increment(ref visibles[0]));

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Background));
        var afterBackground = visibles[0];
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.VisiblePreview));
        var afterPreview = visibles[0];
        _ = await TakeAsync(scheduler, ColumnTwo);

        await Assert.That(afterBackground).IsEqualTo(0);
        await Assert.That(afterPreview).IsEqualTo(1);
    }

    /// <summary>Verifies that a request whose token is already cancelled is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_RefusesACancelledRequest()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var queued = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible) with { CancellationToken = cancelled.Token });

        await Assert.That(queued).IsFalse();
        await Assert.That(scheduler.IsIdle).IsTrue();
        await Assert.That(scheduler.QueueLength).IsEqualTo(0);
    }

    /// <summary>Verifies that requests after the dispose are refused, and a second dispose is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_AfterDispose_Throws()
    {
        using var source = new ScriptedSource(Sheets);
        var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var request = Ask(source, client, 0, RenderPriority.Visible);
        RenderRequest[] batch = [request];

        scheduler.Dispose();
        scheduler.Dispose();

        await Assert.That(() => scheduler.Request(request)).Throws<ObjectDisposedException>();
        await Assert.That(() => scheduler.RequestBatch(batch)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a request for a queued tile merges, repeats change nothing, and a new priority queues it again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_MergesIntoAQueuedTile()
    {
        using var source = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);
        var prefetch = Ask(source, client, 1, RenderPriority.Prefetch);

        var first = scheduler.Request(prefetch);
        var repeated = scheduler.Request(prefetch);
        var changed = scheduler.Request(prefetch with { Width = TileSide + 1 });
        var promoted = scheduler.Request(prefetch with { Priority = RenderPriority.Visible });
        var demoted = scheduler.Request(prefetch with { Priority = RenderPriority.Background });
        var queued = scheduler.QueueLength;
        source.Release();
        var tiles = await TakeAsync(scheduler, ColumnTwo);

        await Assert.That(first).IsTrue();
        await Assert.That(repeated).IsFalse();
        await Assert.That(changed).IsFalse();
        await Assert.That(promoted).IsTrue();
        await Assert.That(demoted).IsTrue();
        await Assert.That(queued).IsEqualTo(ColumnThree);
        await Assert.That(tiles.Length).IsEqualTo(ColumnTwo);
        await Assert.That(source.Renders).IsEqualTo(ColumnTwo);
    }

    /// <summary>Verifies that a request for a running tile merges into it for the same client and source, and queues again for another client.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_ForARunningTile_MergesUnlessTheClientDiffers()
    {
        using var source = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);
        var running = Ask(source, client, 0, RenderPriority.Visible);

        var repeated = scheduler.Request(running);
        var merged = scheduler.Request(running with { Width = TileSide + 1 });
        var otherClient = scheduler.Request(running with { Client = new() });
        source.Release();
        _ = await TakeAsync(scheduler, 1);

        await Assert.That(repeated).IsFalse();
        await Assert.That(merged).IsFalse();
        await Assert.That(otherClient).IsTrue();
    }

    /// <summary>Verifies that a request for a running tile from another source queues again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Request_ForARunningTile_QueuesAgainForAnotherSource()
    {
        using var source = new ScriptedSource(Sheets);
        using var other = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);
        var running = Ask(source, client, 0, RenderPriority.Visible);

        var otherSource = scheduler.Request(running with { Source = other });
        source.Release();
        _ = await TakeAsync(scheduler, 1);

        await Assert.That(otherSource).IsTrue();
        await Assert.That(await Condition.MetAsync(() => other.Renders == 1)).IsTrue();
    }

    /// <summary>Verifies that a batch queues new tiles, skips cancelled and repeated ones, and announces visible work once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestBatch_QueuesTheFrameInOnePass()
    {
        using var source = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var visibles = new int[1];
        using var seen = scheduler.VisibleWorkRequested.SubscribeSafe(_ => Interlocked.Increment(ref visibles[0]));
        await Occupy(source, scheduler, client);
        visibles[0] = 0;
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        RenderRequest[] batch =
        [
            Ask(source, client, 1, RenderPriority.Prefetch) with { CancellationToken = cancelled.Token },
            Ask(source, client, 1, RenderPriority.Prefetch),
            Ask(source, client, ColumnTwo, RenderPriority.Visible),
            Ask(source, client, 1, RenderPriority.Prefetch),
            Ask(source, client, ColumnThree, RenderPriority.Background),
        ];

        var queued = scheduler.RequestBatch(batch);
        var again = scheduler.RequestBatch(batch);
        var background = scheduler.RequestBatch([Ask(source, client, ColumnFour, RenderPriority.Background)]);
        var visibleAnnouncements = visibles[0];
        source.Release();
        var tiles = await TakeAsync(scheduler, ColumnFour + 1);

        await Assert.That(queued).IsEqualTo(ColumnThree);
        await Assert.That(again).IsEqualTo(0);
        await Assert.That(background).IsEqualTo(1);
        await Assert.That(visibleAnnouncements).IsEqualTo(ColumnTwo);
        await Assert.That(tiles.Length).IsEqualTo(ColumnFour + 1);
    }

    /// <summary>Verifies that a batch whose visible-work announcement disposes the scheduler wakes no render thread and reports no new jobs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestBatch_DisposedWhileAnnouncingVisibleWork_ReportsNoJobs()
    {
        using var source = new ScriptedSource(Sheets);
        var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        using var seen = scheduler.VisibleWorkRequested.SubscribeSafe(_ => scheduler.Dispose());

        var queued = scheduler.RequestBatch([Ask(source, client, 0, RenderPriority.Visible)]);

        await Assert.That(queued).IsEqualTo(0);
    }

    /// <summary>Verifies that queued work renders by priority, then by arrival.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Queue_RendersHighestPriorityFirst()
    {
        using var source = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Background));
        _ = scheduler.Request(Ask(source, client, ColumnTwo, RenderPriority.Visible));
        _ = scheduler.Request(Ask(source, client, ColumnThree, RenderPriority.Prefetch));
        _ = scheduler.Request(Ask(source, client, ColumnFour, RenderPriority.VisiblePreview));
        source.Release();
        _ = await TakeAsync(scheduler, ColumnFour + 1);

        await Assert.That(source.RenderedOffsets).IsEquivalentTo([0, ColumnFour, ColumnTwo, ColumnThree, 1], CollectionOrdering.Matching);
    }

    /// <summary>Verifies that invalidating a document cuts loose the tile running for it and leaves queued ones to render the new content.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invalidate_DropsRunningTilesAndKeepsQueuedOnes()
    {
        using var source = new ScriptedSource(Sheets);
        using var elsewhere = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);
        var running = Ask(source, client, 0, RenderPriority.Visible);
        var queued = Ask(source, client, 1, RenderPriority.Visible);
        var other = Ask(elsewhere, client, 0, RenderPriority.Visible);
        _ = scheduler.Request(queued);
        _ = scheduler.Request(other);

        scheduler.Invalidate(source.Id);
        var runningPending = scheduler.IsPending(running.Key);
        var queuedPending = scheduler.IsPending(queued.Key);
        var otherPending = scheduler.IsPending(other.Key);
        source.Release();
        var tiles = await TakeAsync(scheduler, ColumnTwo);

        await Assert.That(runningPending).IsFalse();
        await Assert.That(queuedPending).IsTrue();
        await Assert.That(otherPending).IsTrue();
        await Assert.That(tiles.Select(static tile => tile.Key)).IsEquivalentTo([queued.Key, other.Key]);
        await Assert.That(await Condition.MetAsync(() => scheduler.IsIdle)).IsTrue();
    }

    /// <summary>Verifies that invalidating two documents at once matches a running tile of the second.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Invalidate_TwoDocuments_MatchesEither()
    {
        using var source = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        await Occupy(source, scheduler, client);

        scheduler.Invalidate(source.Id + 1, source.Id);
        source.Release();

        await Assert.That(scheduler.IsPending(Ask(source, client, 0, RenderPriority.Visible).Key)).IsFalse();
        await Assert.That(await Condition.MetAsync(() => scheduler.IsIdle)).IsTrue();
    }

    /// <summary>Verifies that a tile queued under an older generation, with a cancelled token, or for a disposed source is dropped without rendering.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Queue_DropsStaleCancelledAndDisposedRequests()
    {
        using var source = new ScriptedSource(Sheets);
        using var gone = new ScriptedSource(Sheets);
        source.HoldRenders();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var current = new RenderClient();
        await Occupy(source, scheduler, client);
        using var cancelled = new CancellationTokenSource();
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible));
        _ = scheduler.Request(Ask(source, current, ColumnTwo, RenderPriority.Visible) with { CancellationToken = cancelled.Token });
        _ = scheduler.Request(Ask(gone, current, ColumnThree, RenderPriority.Visible));
        _ = client.Advance();
        await cancelled.CancelAsync();
        gone.MarkDisposed();
        source.Release();
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
        await Assert.That(source.Renders).IsEqualTo(1);
        await Assert.That(gone.Renders).IsEqualTo(0);
    }

    /// <summary>Verifies that a render that reports failure loses its tile and frees its slot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_ReportingFailure_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets) { RenderSucceeds = false };
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
        await Assert.That(source.Renders).IsEqualTo(1);
    }

    /// <summary>Verifies that a render that throws loses its tile but not the render thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_Throwing_LosesTheTileNotTheThread()
    {
        using var source = new ScriptedSource(Sheets);
        source.WhenRendering = static render =>
        {
            if (render.OffsetX == 0)
            {
                throw new InvalidOperationException("A damaged page.");
            }
        };
        var logger = new RecordingLogger();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory()) { Logger = logger };
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => scheduler.IsIdle);
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible));
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(tiles[0].Key.Column).IsEqualTo((short)1);
        await Assert.That(logger.Entries).Contains(static entry => entry.Level == LogLevel.Warning && entry.Message.StartsWith("Render failed", StringComparison.Ordinal));
    }

    /// <summary>Verifies that a render stopped by its own cancellation, or by a disposed surface, ends quietly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_Cancelled_EndsQuietly()
    {
        using var source = new ScriptedSource(Sheets);
        using var cancelled = new CancellationTokenSource();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        source.WhenRendering = render =>
        {
            if (render.OffsetX == 0)
            {
                cancelled.Cancel();
                cancelled.Token.ThrowIfCancellationRequested();
            }

            if (render.OffsetX == 1)
            {
                throw new ObjectDisposedException("surface");
            }

            if (render.OffsetX == ColumnTwo)
            {
                throw new OperationCanceledException();
            }
        };

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible) with { CancellationToken = cancelled.Token });
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible));
        _ = scheduler.Request(Ask(source, client, ColumnTwo, RenderPriority.Visible));
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
        await Assert.That(source.Renders).IsEqualTo(ColumnThree);
    }

    /// <summary>Verifies that a tile whose cancellation arrives after the render is dropped, and its pixels are not toned for nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_CancelledAfterwards_IsDropped()
    {
        using var source = new ScriptedSource(Sheets);
        using var cancelled = new CancellationTokenSource();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        source.WhenRendering = _ => cancelled.Cancel();
        var request = Ask(source, client, 0, RenderPriority.Visible) with { CancellationToken = cancelled.Token, Tone = new(NightPaper, NightInk) };

        _ = scheduler.Request(request);
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
    }

    /// <summary>Verifies that a render whose client moved on, or whose document changed, mid-render is not delivered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_WhoseResultIsUnwanted_IsNotDelivered()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        RenderClient other = new();
        var tone = new SheetTone(NightPaper, NightInk);
        source.WhenRendering = render =>
        {
            if (render.OffsetX == 0)
            {
                _ = client.Advance();
            }
            else
            {
                scheduler.Invalidate(source.Id);
            }
        };

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible) with { Tone = tone });
        _ = scheduler.Request(Ask(source, other, 1, RenderPriority.Visible) with { Tone = tone });
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
        await Assert.That(source.Renders).IsEqualTo(ColumnTwo);
    }

    /// <summary>Verifies that a source disposed while its tile renders has the tile dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_ForASourceDisposedMeanwhile_IsDropped()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        source.WhenRendering = _ => source.MarkDisposed();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        var drained = await DrainUntilIdle(scheduler);

        await Assert.That(drained).IsEqualTo(0);
    }

    /// <summary>Verifies that a surface that prepares requests itself delivers its tile when it succeeds and loses it when it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PreparationSurface_PreparesTheRequestItself()
    {
        using var source = new ScriptedSource(Sheets);
        var factory = new FakeSurfaceFactory(static (_, _) => new PreparingSurface(static (request, _) => request.Key.Column == 0));
        using var scheduler = new RenderScheduler(factory);
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible));
        var drained = await DrainUntilIdle(scheduler);
        PreparingSurface[] made = [.. factory.Made.Cast<PreparingSurface>()];

        await Assert.That(drained).IsEqualTo(1);
        await Assert.That(made.Length).IsEqualTo(ColumnTwo);
        await Assert.That(source.Renders).IsEqualTo(0);

        // The failed tile's surface was disposed by the scheduler, the delivered one by the drain.
        await Assert.That(made.Count(static surface => surface.IsDisposed)).IsEqualTo(ColumnTwo);
    }

    /// <summary>Verifies that a surface factory that throws loses the tile and not the render thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SurfaceFactory_Throwing_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        var made = new int[1];
        var factory = new FakeSurfaceFactory(
            (width, height) =>
            {
                if (Interlocked.Increment(ref made[0]) == 1)
                {
                    throw new InvalidOperationException("No memory for a surface.");
                }

                return new CpuPixelSurface(width, height);
            });
        using var scheduler = new RenderScheduler(factory);
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => scheduler.IsIdle);
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible));
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(tiles.Length).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies that a factory that fails before it makes a surface, because it was disposed or because the request was cancelled,
    /// loses the tile quietly and the render thread goes on.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SurfaceFactory_FailingBeforeASurface_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        using var cancelled = new CancellationTokenSource();
        var made = new int[1];
        var factory = new FakeSurfaceFactory(
            (width, height) =>
            {
                var call = Interlocked.Increment(ref made[0]);
                if (call == 1)
                {
                    throw new ObjectDisposedException("factory");
                }

                if (call == ColumnTwo)
                {
                    cancelled.Cancel();
                    throw new OperationCanceledException(cancelled.Token);
                }

                return new CpuPixelSurface(width, height);
            });
        using var scheduler = new RenderScheduler(factory);
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => scheduler.IsIdle);
        _ = scheduler.Request(Ask(source, client, 1, RenderPriority.Visible) with { CancellationToken = cancelled.Token });
        await Condition.MetAsync(() => scheduler.IsIdle);
        _ = scheduler.Request(Ask(source, client, ColumnTwo, RenderPriority.Visible));
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(tiles.Single().Key.Column).IsEqualTo((short)ColumnTwo);
    }

    /// <summary>
    /// Verifies that a failed render forgets only the work it started: not a tile its document dropped meanwhile, and not a newer
    /// request for the same tile from another client, which still renders.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Render_Failing_ForgetsOnlyItsOwnWork()
    {
        using var source = new ScriptedSource(Sheets) { RenderSucceeds = false };
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var other = new RenderClient();
        var request = Ask(source, client, 0, RenderPriority.Visible);
        source.WhenRendering = _ => scheduler.Invalidate(source.Id);

        _ = scheduler.Request(request);
        var dropped = await Condition.MetAsync(() => scheduler.IsIdle && source.Renders == 1);
        source.WhenRendering = rendering =>
        {
            source.WhenRendering = null;
            _ = scheduler.Request(Ask(source, other, 0, RenderPriority.Visible));
        };
        _ = scheduler.Request(request);
        var both = await Condition.MetAsync(() => scheduler.IsIdle && source.Renders == ColumnThree);

        await Assert.That(dropped).IsTrue();
        await Assert.That(both).IsTrue();
    }

    /// <summary>Verifies that a page that fails to prepare after its document changed leaves the newer request for the tile to render.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_FailingAfterAChange_LeavesTheNewerRequest()
    {
        using var source = new ScriptedSource(Sheets);
        var first = new Signal<RxVoid>();
        var second = new Signal<RxVoid>();

        // The page is ready once both waits are over, as a source that finished preparing it would say.
        source.Preparing = _ => source.Prepares switch
        {
            1 => first,
            ColumnTwo => second,
            _ => Signal.Return(RxVoid.Default),
        };
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var request = Ask(source, client, 0, RenderPriority.Visible);

        _ = scheduler.Request(request);
        await Condition.MetAsync(() => source.Prepares == 1);
        scheduler.Invalidate(source.Id);
        _ = scheduler.Request(request);
        await Condition.MetAsync(() => source.Prepares == ColumnTwo);
        first.OnError(new InvalidOperationException("The old page could not be read."));
        var kept = scheduler.IsPending(request.Key);
        second.OnNext(RxVoid.Default);
        second.OnCompleted();
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(kept).IsTrue();
        await Assert.That(tiles.Length).IsEqualTo(1);
    }

    /// <summary>Verifies that a released semaphore wakes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Semaphore_OnceReleased_WakesNothing()
    {
        var semaphore = new SemaphoreSlim(0);
        var woken = RenderScheduler.TryRelease(semaphore, 1);
        semaphore.Dispose();

        await Assert.That(woken).IsTrue();
        await Assert.That(RenderScheduler.TryRelease(semaphore, 1)).IsFalse();
    }

    /// <summary>Verifies that disposing with several render threads releases what they share once the last of them stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WithSeveralThreads_CompletesOnce()
    {
        var scheduler = new RenderScheduler(new CpuSurfaceFactory(), Workers);
        var completed = new int[1];
        using var done = scheduler.Completed.SubscribeSafe(static _ => { }, static _ => { }, () => Interlocked.Increment(ref completed[0]));

        scheduler.Dispose();
        scheduler.Dispose();
        var finished = await Condition.MetAsync(() => Volatile.Read(ref completed[0]) > 0);

        await Assert.That(finished).IsTrue();
        await Assert.That(completed[0]).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies that a page that becomes ready as its request is cancelled, or as the scheduler stops, queues nothing: the request's
    /// and the scheduler's tokens tell the app first, and the app makes the page ready from there.
    /// </summary>
    /// <param name="stopScheduler">Whether the scheduler stops, rather than the request being cancelled.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Preparation_ReadyAsItsWorkEnds_QueuesNothing(bool stopScheduler)
    {
        using var source = new ScriptedSource(Sheets);
        using var barrier = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => gate;
        using var cancelled = new CancellationTokenSource();
        var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible) with { CancellationToken = cancelled.Token });
        await Condition.MetAsync(() => source.Prepares == 1);
        _ = await RenderThread.MovedOnAsync(scheduler, barrier);
        var token = stopScheduler ? scheduler.ShutdownToken : cancelled.Token;

        // Registered after the scheduler's own, so it runs before them.
        await using var ready = token.UnsafeRegister(static state => ((Signal<RxVoid>)state!).OnNext(RxVoid.Default), gate);
        if (stopScheduler)
        {
            scheduler.Dispose();
        }
        else
        {
            await cancelled.CancelAsync();
        }

        var rendered = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        scheduler.Dispose();

        await Assert.That(rendered).IsFalse();
    }

    /// <summary>Verifies that a page that is not ready is prepared off the render thread, and its tile renders once the page is ready.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_ThatArrivesLater_RequeuesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();

        // The page is ready the second time it is asked for, as a source that finished preparing it would say.
        source.Preparing = _ => source.Prepares == 1 ? gate : Signal.Return(RxVoid.Default);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var request = Ask(source, client, 0, RenderPriority.Visible);

        _ = scheduler.Request(request);
        var waiting = await Condition.MetAsync(() => source.Prepares == 1);
        var renderedEarly = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        var pending = scheduler.IsPending(request.Key);
        gate.OnNext(RxVoid.Default);
        gate.OnCompleted();
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(waiting).IsTrue();
        await Assert.That(renderedEarly).IsFalse();
        await Assert.That(pending).IsTrue();
        await Assert.That(tiles.Length).IsEqualTo(1);
        await Assert.That(source.Renders).IsEqualTo(1);
    }

    /// <summary>Verifies that a page that is never ready at once is drawn after it says it is ready, without being prepared again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_NeverReadyAtOnce_DrawsTheTileOnceReady()
    {
        using var source = new ScriptedSource(Sheets);
        var gates = new ConcurrentQueue<ReplaySignal<RxVoid>>();

        // Each time the page is asked for, it is ready only later, as a source that always reads asynchronously would say.
        source.Preparing = _ =>
        {
            var gate = new ReplaySignal<RxVoid>();
            gates.Enqueue(gate);
            return gate;
        };
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        _ = await Condition.MetAsync(() => !gates.IsEmpty);
        var renderedEarly = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        _ = gates.TryPeek(out var first);
        first!.OnNext(RxVoid.Default);
        first.OnCompleted();
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(renderedEarly).IsFalse();
        await Assert.That(tiles.Length).IsEqualTo(1);
        await Assert.That(source.Prepares).IsEqualTo(1);
    }

    /// <summary>Verifies that a preparation that ends without ever saying the page is ready loses its tile, so the scheduler comes to rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_EndingWithoutBeingReady_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        source.Preparing = static _ => Signal.Empty<RxVoid>();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        var idle = await Condition.MetAsync(() => scheduler.IsIdle && source.Prepares == 1);

        await Assert.That(idle).IsTrue();
        await Assert.That(source.Renders).IsEqualTo(0);
    }

    /// <summary>
    /// Verifies that a preparation that fails for a request another client has since replaced leaves the newer request, even
    /// when a render thread has already taken it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_FailingForAReplacedRequest_LeavesTheNewerOne()
    {
        using var source = new ScriptedSource(Sheets);
        ReplaySignal<RxVoid>[] gates = [new(), new()];
        var first = gates[0];
        var second = gates[1];
        source.Preparing = _ => gates[source.Prepares - 1];
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var replaced = new RenderClient();
        var replacing = new RenderClient();

        _ = scheduler.Request(Ask(source, replaced, 0, RenderPriority.Visible));
        _ = await Condition.MetAsync(() => source.Prepares == 1);
        var newer = Ask(source, replacing, 0, RenderPriority.Visible);
        _ = scheduler.Request(newer);
        _ = await Condition.MetAsync(() => source.Prepares == ColumnTwo);
        first.OnError(new InvalidOperationException("The page could not be read for the first request."));
        var kept = scheduler.IsPending(newer.Key);
        second.OnNext(RxVoid.Default);
        second.OnCompleted();
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(kept).IsTrue();
        await Assert.That(tiles.Length).IsEqualTo(1);
    }

    /// <summary>Verifies that a page that fails to prepare loses its tile, whether it fails at once or after waiting.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_ThatFails_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        source.Preparing = static _ => throw new InvalidOperationException("The page could not be read.");
        var logger = new RecordingLogger();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory()) { Logger = logger };
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        var idle = await Condition.MetAsync(() => scheduler.IsIdle && source.Prepares == 1);

        await Assert.That(idle).IsTrue();
        await Assert.That(source.Renders).IsEqualTo(0);
        await Assert.That(logger.Entries).Contains(static entry => entry.Level == LogLevel.Warning && entry.Message.StartsWith("Page preparation failed", StringComparison.Ordinal));
    }

    /// <summary>Verifies that a failure that means the process is failing is reported, not hidden, and the other tiles still render.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_FailingFatally_IsReportedAndTheThreadSurvives()
    {
        using var broken = new ScriptedSource(Sheets);
        using var healthy = new ScriptedSource(Sheets);
        broken.Preparing = static _ => throw new MemoryShortageException();
        var logger = new RecordingLogger();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory()) { Logger = logger };
        var client = new RenderClient();

        _ = scheduler.Request(Ask(broken, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => broken.Prepares == 1);
        _ = scheduler.Request(Ask(healthy, client, 0, RenderPriority.Visible));
        var tiles = await TakeAsync(scheduler, 1);
        var reported = await Condition.MetAsync(() => Array.Exists(logger.Entries, static entry => entry is { Level: LogLevel.Error, Exception: MemoryShortageException }));
        var idle = await Condition.MetAsync(() => scheduler.IsIdle);

        await Assert.That(tiles.Length).IsEqualTo(1);
        await Assert.That(broken.Renders).IsEqualTo(0);
        await Assert.That(reported).IsTrue();
        await Assert.That(idle).IsTrue();
    }

    /// <summary>Verifies that a request cancelled while its page is preparing is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_CancelledWhileWaiting_LosesTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => gate;
        using var cancelled = new CancellationTokenSource();
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible) with { CancellationToken = cancelled.Token });
        await Condition.MetAsync(() => source.Prepares == 1);
        await cancelled.CancelAsync();
        var idle = await Condition.MetAsync(() => scheduler.IsIdle);

        await Assert.That(idle).IsTrue();
        await Assert.That(source.Renders).IsEqualTo(0);
    }

    /// <summary>Verifies that a page that becomes ready after its document changed does not requeue the old tile, and the new request renders.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_OfAnInvalidatedTile_IsNotRequeued()
    {
        using var source = new ScriptedSource(Sheets);
        var gates = new List<Signal<RxVoid>>();
        source.Preparing = _ =>
        {
            // The first two preparations wait; the page is ready the third time it is asked for.
            if (source.Prepares > ColumnTwo)
            {
                return Signal.Return(RxVoid.Default);
            }

            var gate = new Signal<RxVoid>();
            lock (gates)
            {
                gates.Add(gate);
            }

            return gate;
        };
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        var request = Ask(source, client, 0, RenderPriority.Visible);

        // The first preparation is cut loose by the change, the second is for the request made after it.
        _ = scheduler.Request(request);
        await Condition.MetAsync(() => source.Prepares == 1);
        scheduler.Invalidate(source.Id);
        var gone = scheduler.IsPending(request.Key);
        _ = scheduler.Request(request);
        await Condition.MetAsync(() => source.Prepares == ColumnTwo);
        Signal<RxVoid>[] made;
        lock (gates)
        {
            made = [.. gates];
        }

        made[0].OnNext(RxVoid.Default);
        made[0].OnCompleted();
        var early = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        made[1].OnNext(RxVoid.Default);
        made[1].OnCompleted();
        var tiles = await TakeAsync(scheduler, 1);

        await Assert.That(gone).IsFalse();
        await Assert.That(early).IsFalse();
        await Assert.That(tiles.Length).IsEqualTo(1);
        await Assert.That(source.Renders).IsEqualTo(1);
    }

    /// <summary>Verifies that a page that becomes ready after its tile was dropped queues nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Preparation_OfADroppedTile_QueuesNothing()
    {
        using var source = new ScriptedSource(Sheets);
        using var barrier = new ScriptedSource(Sheets);
        var gate = new Signal<RxVoid>();
        source.Preparing = _ => gate;
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => source.Prepares == 1);
        _ = await RenderThread.MovedOnAsync(scheduler, barrier);
        scheduler.Invalidate(source.Id);
        gate.OnNext(RxVoid.Default);
        gate.OnCompleted();
        var rendered = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        var pending = scheduler.IsPending(Ask(source, client, 0, RenderPriority.Visible).Key);

        await Assert.That(rendered).IsFalse();
        await Assert.That(pending).IsFalse();
    }

    /// <summary>Verifies that several render threads share the work, each tile rendering once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Workers_ShareTheTiles()
    {
        using var source = new ScriptedSource(Sheets);
        using var scheduler = new RenderScheduler(new CpuSurfaceFactory(), Workers);
        var client = new RenderClient();
        for (var column = 0; column < ManyTiles; column++)
        {
            _ = scheduler.Request(Ask(source, client, column, RenderPriority.Prefetch));
        }

        var tiles = await TakeAsync(scheduler, ManyTiles);

        await Assert.That(tiles.Select(static tile => tile.Key.Column).Distinct().Count()).IsEqualTo(ManyTiles);
        await Assert.That(source.Renders).IsEqualTo(ManyTiles);
    }

    /// <summary>
    /// Verifies that a waiting render thread stops without an exception. Building one takes a lock the whole process shares, so
    /// many schedulers closing at once would hold up every other thread that raises an error, for seconds.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_StopsAWaitingThreadWithoutAnException()
    {
        using var source = new ScriptedSource(Sheets);
        Thread[] renderThread = [Thread.CurrentThread];
        source.WhenRendering = _ => renderThread[0] = Thread.CurrentThread;
        var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        var client = new RenderClient();
        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        _ = await TakeAsync(scheduler, 1);
        var thread = renderThread[0];
        var waiting = await Condition.MetAsync(() => (thread.ThreadState & System.Threading.ThreadState.WaitSleepJoin) != 0);
        var raised = new ConcurrentQueue<Exception>();

        EventHandler<FirstChanceExceptionEventArgs> record = (_, args) =>
        {
            if (Thread.CurrentThread != thread)
            {
                return;
            }

            raised.Enqueue(args.Exception);
        };

        AppDomain.CurrentDomain.FirstChanceException += record;
        scheduler.Dispose();
        var ended = await Condition.MetAsync(() => !thread.IsAlive);
        AppDomain.CurrentDomain.FirstChanceException -= record;

        await Assert.That(waiting).IsTrue();
        await Assert.That(ended).IsTrue();
        await Assert.That(raised).IsEmpty();
    }

    /// <summary>Verifies that disposing releases the finished tiles nobody took, and the scheduler stops work.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ReleasesFinishedTiles()
    {
        using var source = new ScriptedSource(Sheets);
        var factory = new FakeSurfaceFactory(static (_, _) => new PreparingSurface(static (_, _) => true));
        var scheduler = new RenderScheduler(factory);
        var client = new RenderClient();
        var completions = new int[1];
        using var done = scheduler.Completed.SubscribeSafe(_ => Interlocked.Increment(ref completions[0]));

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => completions[0] > 0);
        scheduler.Dispose();

        var surface = (PreparingSurface)factory.Made[0];
        await Assert.That(await Condition.MetAsync(() => surface.IsDisposed)).IsTrue();
    }

    /// <summary>Verifies that disposing while a tile renders drops the tile when it ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhileRendering_DropsTheTile()
    {
        using var source = new ScriptedSource(Sheets);
        using var started = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        var factory = new FakeSurfaceFactory(
            (_, _) => new PreparingSurface(
                (_, token) =>
                {
                    started.Set();
                    return release.Wait(ReleaseLimit, token);
                }));
        var scheduler = new RenderScheduler(factory);
        var client = new RenderClient();

        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        await Condition.MetAsync(() => started.IsSet);
        scheduler.Dispose();
        release.Set();

        var surface = (PreparingSurface)factory.Made[0];
        await Assert.That(await Condition.MetAsync(() => surface.IsDisposed)).IsTrue();
    }

    /// <summary>Makes a request for a tile column of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="client">The client.</param>
    /// <param name="column">The tile column, which is also the horizontal offset the source sees.</param>
    /// <param name="priority">The priority.</param>
    /// <returns>The request.</returns>
    private static RenderRequest Ask(ScriptedSource source, RenderClient client, int column, RenderPriority priority) =>
        new(
            new TileKey(source.Id, 0, Scale, 0, (short)column, 0),
            source,
            new SheetRender(0, 1, column, 0),
            TileSide,
            TileSide,
            priority,
            client,
            client.Generation,
            SheetTone.None);

    /// <summary>Starts a held render of the first tile and waits until the render thread is inside it, so later requests queue behind it.</summary>
    /// <param name="source">The source, set to hold its renders.</param>
    /// <param name="scheduler">The scheduler, with one render thread.</param>
    /// <param name="client">The client.</param>
    /// <returns>A task representing the asynchronous wait.</returns>
    private static async Task Occupy(ScriptedSource source, RenderScheduler scheduler, RenderClient client)
    {
        _ = scheduler.Request(Ask(source, client, 0, RenderPriority.Visible));
        _ = await Condition.MetAsync(() => source.HoldStarted);
    }

    /// <summary>Takes finished tiles until the wanted number has come.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="count">The tiles wanted.</param>
    /// <returns>The tiles taken.</returns>
    private static async Task<RenderedTile[]> TakeAsync(RenderScheduler scheduler, int count)
    {
        var taken = new List<RenderedTile>();
        _ = await Condition.MetAsync(() =>
        {
            while (scheduler.TryTakeCompleted(out var tile))
            {
                taken.Add(tile);
            }

            return taken.Count >= count;
        });
        return [.. taken];
    }

    /// <summary>Takes and releases finished tiles until the scheduler has nothing queued or pending.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <returns>The tiles that were delivered.</returns>
    private static async Task<int> DrainUntilIdle(RenderScheduler scheduler)
    {
        var delivered = 0;
        _ = await Condition.MetAsync(() =>
        {
            while (scheduler.TryTakeCompleted(out var tile))
            {
                delivered++;
                tile.Surface.Dispose();
            }

            return scheduler.IsIdle;
        });
        return delivered;
    }

    /// <summary>Reads the first pixel of a tile.</summary>
    /// <param name="tile">The tile, rendered on the CPU.</param>
    /// <returns>The pixel as 0xAARRGGBB.</returns>
    private static uint PixelOf(in RenderedTile tile) => BitConverter.ToUInt32(((CpuPixelSurface)tile.Surface).Pixels);
}
