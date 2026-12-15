// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Asks for tiles while a render is held, changes what is wanted, then lets the render end in any way.</summary>
public sealed class RenderSchedulerFuzzTests
{
    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>The most steps.</summary>
    private const int MostSteps = 12;

    /// <summary>The largest number a step chooses with.</summary>
    private const int Choices = 100;

    /// <summary>The number of columns tiles are asked for.</summary>
    private const int Columns = 3;

    /// <summary>The ways a render ends.</summary>
    private const int Endings = 8;

    /// <summary>The beats a render is watched for before it counts as not coming.</summary>
    private const int QuietBeats = 20;

    /// <summary>What happens as a page becomes ready.</summary>
    private enum Change
    {
        /// <summary>Nothing happens.</summary>
        None = 0,

        /// <summary>The request is cancelled.</summary>
        Cancel = 1,

        /// <summary>The scheduler stops.</summary>
        Stop = 2,

        /// <summary>The document changes.</summary>
        Invalidate = 3,

        /// <summary>The document changes and the tile is asked for again.</summary>
        AskAgain = 4,

        /// <summary>Another client asks for the tile, and the render thread takes its request before the page is ready.</summary>
        Replace = 5,

        /// <summary>Another client asks for the tile while the render thread is busy, so its request still waits when the page is ready.</summary>
        ReplaceWaiting = 6,
    }

    /// <summary>Verifies that whatever is asked for, taken back or closed while a tile renders, the scheduler comes to rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequests_AroundAHeldRender_ComeToRest()
    {
        var checkedCases = 0;
        var step = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second));
        await Gen.Select(step.Array[0, MostSteps], Gen.Int[0, Endings - 1]).SampleAsync(
            async (steps, ending) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return await Run(steps, ending);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>
    /// Verifies a page that becomes ready renders only while its tile is still wanted: not as its request is cancelled or the
    /// scheduler stops, and not once its document has changed, whether or not the tile was asked for again. A page that becomes
    /// ready for a request another client has replaced renders the tile for the newer request, once that one is ready for it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPage_ReadyAroundAChange_RendersOnlyWhenStillWanted()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Int[0, (int)Change.ReplaceWaiting], Gen.Int[0, Columns - 1]).SampleAsync(
            async (change, column) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return await ReadyAround((Change)change, column);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Makes a page ready around a change and watches whether its tile renders.</summary>
    /// <param name="change">What happens as the page becomes ready.</param>
    /// <param name="column">The tile's column.</param>
    /// <returns><see langword="true"/> when the tile rendered only if it was still wanted.</returns>
    private static async Task<bool> ReadyAround(Change change, int column)
    {
        using var source = new ScriptedSource(Columns);
        var first = new Signal<RxVoid>();
        var second = new Signal<RxVoid>();

        // The page asked for again after a change is still not ready; a page asked for again as ready says so.
        var waits = change is Change.AskAgain or Change.Replace ? 1 + 1 : 1;
        source.Preparing = _ => source.Prepares switch
        {
            1 => first,
            var made when made <= waits => second,
            _ => Signal.Return(RxVoid.Default),
        };
        using var cancelled = new CancellationTokenSource();
        var scheduler = new RenderScheduler(new CpuSurfaceFactory());
        using var stopping = new SingleDisposable(scheduler);
        var stage = new Stage([source], [new()], cancelled.Token);
        var request = stage.Ask(new(0, column, 0)) with { CancellationToken = cancelled.Token };
        _ = scheduler.Request(request);

        // A page that becomes ready before it is listened for would be lost, and one that becomes ready before the render thread
        // has stopped waiting inside the call that listens is drawn at once, so wait until the thread has moved on.
        using var barrier = new ScriptedSource(Columns);
        if (!await Condition.MetAsync(() => first.HasObservers) || !await RenderThread.MovedOnAsync(scheduler, barrier))
        {
            return false;
        }

        var client = new RenderClient();
        var newer = request with { Client = client, Generation = client.Generation };
        switch (change)
        {
            case Change.Replace:
                return await ReplaceTaken(source, scheduler, newer, first, second);

            case Change.ReplaceWaiting:
                return await ReplaceWaiting(source, scheduler, newer, first);

            default:
            {
                await ReadyDuring(change, source, scheduler, request, cancelled, first, waits);
                return change == Change.None
                    ? await Condition.MetAsync(() => source.Renders > 0)
                    : !await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
            }
        }
    }

    /// <summary>Makes the page ready as a change happens to its tile.</summary>
    /// <param name="change">What happens.</param>
    /// <param name="source">The tile's source.</param>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="request">The tile's request.</param>
    /// <param name="cancelled">The source of the request's cancellation.</param>
    /// <param name="first">The page the request waits on.</param>
    /// <param name="waits">The preparations made before the page is ready at once.</param>
    /// <returns>A task representing the change.</returns>
    private static async Task ReadyDuring(
        Change change,
        ScriptedSource source,
        RenderScheduler scheduler,
        RenderRequest request,
        CancellationTokenSource cancelled,
        Signal<RxVoid> first,
        int waits)
    {
        // Registered after the scheduler's own, so it runs before them as the token is cancelled.
        var token = change == Change.Stop ? scheduler.ShutdownToken : cancelled.Token;
        await using var ready = token.UnsafeRegister(static state => ((Signal<RxVoid>)state!).OnNext(RxVoid.Default), first);
        switch (change)
        {
            case Change.Cancel:
            {
                await cancelled.CancelAsync();
                break;
            }

            case Change.Stop:
            {
                scheduler.Dispose();
                break;
            }

            default:
            {
                if (change != Change.None)
                {
                    scheduler.Invalidate(source.Id);
                }

                if (change == Change.AskAgain)
                {
                    _ = scheduler.Request(request);
                    _ = await Condition.MetAsync(() => source.Prepares == waits);
                }

                first.OnNext(RxVoid.Default);
                break;
            }
        }
    }

    /// <summary>Has the render thread take a newer request while the page is preparing, then makes the page ready for each.</summary>
    /// <param name="source">The tile's source.</param>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="newer">The other client's request.</param>
    /// <param name="first">The page the first request waits on.</param>
    /// <param name="second">The page the newer request waits on.</param>
    /// <returns><see langword="true"/> when the tile rendered only once the newer request's page was ready.</returns>
    private static async Task<bool> ReplaceTaken(ScriptedSource source, RenderScheduler scheduler, RenderRequest newer, Signal<RxVoid> first, Signal<RxVoid> second)
    {
        _ = scheduler.Request(newer);
        var taken = await Condition.MetAsync(() => second.HasObservers);
        first.OnNext(RxVoid.Default);
        var early = await Condition.HeldWithinAsync(() => source.Renders > 0, QuietBeats);
        second.OnNext(RxVoid.Default);
        return taken && !early && await Condition.MetAsync(() => source.Renders > 0);
    }

    /// <summary>Makes the page ready while a newer request for its tile waits behind a held render.</summary>
    /// <param name="source">The tile's source.</param>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="newer">The other client's request.</param>
    /// <param name="first">The page the first request waits on.</param>
    /// <returns><see langword="true"/> when the newer request rendered without preparing the page again.</returns>
    private static async Task<bool> ReplaceWaiting(ScriptedSource source, RenderScheduler scheduler, RenderRequest newer, Signal<RxVoid> first)
    {
        using var busy = new ScriptedSource(Columns);
        busy.HoldRenders();
        _ = scheduler.Request(new Stage([busy], [new()], CancellationToken.None).Ask(new(0, 0, 0)));
        var held = await Condition.MetAsync(() => busy.HoldStarted);
        _ = scheduler.Request(newer);
        first.OnNext(RxVoid.Default);
        busy.Release();
        return held && await Condition.MetAsync(() => source.Renders > 0) && source.Prepares == 1;
    }

    /// <summary>Holds the first render, takes the steps, lets the render end and drains the scheduler.</summary>
    /// <param name="steps">The steps.</param>
    /// <param name="ending">How the held render ends.</param>
    /// <returns><see langword="true"/> when the scheduler came to rest.</returns>
    private static async Task<bool> Run(Step[] steps, int ending)
    {
        using var source = new ScriptedSource(Columns);
        using var other = new ScriptedSource(Columns);
        using var cancelled = new CancellationTokenSource();
        var scheduler = new RenderScheduler(new Surfaces(ending == Endings - 1 ? cancelled : null), 1) { Logger = new RecordingLogger() };

        // One ending draws nothing.
        source.RenderSucceeds = ending != Endings - (1 + 1);
        source.HoldRenders();
        var hold = source.WhenRendering;
        source.WhenRendering = render =>
        {
            hold?.Invoke(render);
            End(ending, cancelled);
        };
        var stage = new Stage([source, other], [new(), new()], cancelled.Token);
        _ = scheduler.Request(stage.Ask(new(0, 0, 0)));

        // A surface refused as the render is cancelled never reaches the source.
        var started = ending == Endings - 1 || await Condition.MetAsync(() => source.HoldStarted);
        foreach (var next in steps)
        {
            Take(scheduler, stage, next);
        }

        source.Release();
        var rested = await Condition.MetAsync(() =>
        {
            // A finished tile waits to be taken before the scheduler is idle.
            while (scheduler.TryTakeCompleted(out var tile))
            {
                tile.Surface.Dispose();
            }

            return scheduler.IsIdle;
        });

        // Disposing again does nothing.
        scheduler.Dispose();
        scheduler.Dispose();
        return started && rested;
    }

    /// <summary>Ends a render the chosen way.</summary>
    /// <param name="ending">The way.</param>
    /// <param name="cancelled">The source of the requests' cancellation.</param>
    /// <exception cref="OperationCanceledException">The render was cancelled.</exception>
    /// <exception cref="ObjectDisposedException">The surface was disposed.</exception>
    /// <exception cref="InvalidOperationException">The page is damaged.</exception>
    private static void End(int ending, CancellationTokenSource cancelled)
    {
        switch (ending)
        {
            case 0 or Endings - (1 + 1):
            {
                return;
            }

            case 1:
            {
                cancelled.Cancel();
                cancelled.Token.ThrowIfCancellationRequested();
                return;
            }

            case 1 + 1:
            {
                cancelled.Cancel();
                return;
            }

            case 1 + 1 + 1:
            {
                throw new ObjectDisposedException(nameof(ScriptedSource));
            }

            case 1 + 1 + 1 + 1:
            {
                throw new OperationCanceledException("The tile is no longer wanted.");
            }

            default:
            {
                throw new InvalidOperationException("A damaged page.");
            }
        }
    }

    /// <summary>Takes one step.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="stage">The sources and clients.</param>
    /// <param name="step">The step.</param>
    private static void Take(RenderScheduler scheduler, Stage stage, Step step)
    {
        switch (step.Kind)
        {
            case 0 or 1:
            {
                _ = scheduler.Request(stage.Ask(step));
                break;
            }

            case 1 + 1:
            {
                _ = scheduler.RequestBatch([stage.Ask(step), stage.Ask(step with { First = step.Second })]);
                break;
            }

            case 1 + 1 + 1:
            {
                scheduler.Invalidate(stage.Sources[step.First % stage.Sources.Length].Id);
                break;
            }

            case 1 + 1 + 1 + 1:
            {
                _ = stage.Clients[step.First % stage.Clients.Length].Advance();
                break;
            }

            default:
            {
                stage.Sources[1].MarkDisposed();
                break;
            }
        }
    }

    /// <summary>Makes surfaces, or cancels the render and refuses to.</summary>
    /// <param name="Refusing">The cancellation a refusal comes with, or <see langword="null"/> to make surfaces.</param>
    private sealed record Surfaces(CancellationTokenSource? Refusing) : IRenderSurfaceFactory
    {
        /// <summary>The factory that makes the surfaces.</summary>
        private readonly CpuSurfaceFactory _made = new();

        /// <inheritdoc/>
        public IRenderSurface Create(int width, int height)
        {
            if (Refusing is null)
            {
                return _made.Create(width, height);
            }

            Refusing.Cancel();
            throw new OperationCanceledException(Refusing.Token);
        }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a tile and a source.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);

    /// <summary>What tiles are asked of and for.</summary>
    /// <param name="Sources">The sources.</param>
    /// <param name="Clients">The clients.</param>
    /// <param name="Token">The requests' cancellation.</param>
    private sealed record Stage(ScriptedSource[] Sources, RenderClient[] Clients, CancellationToken Token)
    {
        /// <summary>The side of a tile.</summary>
        private const int Side = 16;

        /// <summary>The scale of every tile.</summary>
        private const int Scale = 1000;

        /// <summary>Writes the request a step asks.</summary>
        /// <param name="step">The step.</param>
        /// <returns>The request.</returns>
        internal RenderRequest Ask(Step step)
        {
            var column = step.First % Columns;
            var source = Sources[step.First / Columns % Sources.Length];
            var client = Clients[step.Second % Clients.Length];
            var priority = (RenderPriority)(step.Second / Clients.Length % ((int)RenderPriority.Background + 1));
            return new(
                new TileKey(source.Id, 0, Scale, 0, (short)column, 0),
                source,
                new SheetRender(0, 1, column, 0),
                Side + (step.Second % (1 + 1)),
                Side,
                priority,
                client,
                client.Generation,
                SheetTone.None) { CancellationToken = step.First % Kinds == 0 ? Token : CancellationToken.None };
        }
    }
}
