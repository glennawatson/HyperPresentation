// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Asks for tiles and neighbouring sheets in any order, from sources that answer any way.</summary>
public sealed class RenderFuzzTests
{
    /// <summary>The most steps of a run.</summary>
    private const int MostSteps = 24;

    /// <summary>The kinds of scheduler step.</summary>
    private const int SchedulerKinds = 11;

    /// <summary>The kinds of scheduler step that ask for tiles or withdraw them.</summary>
    private const int RequestKinds = 4;

    /// <summary>The kinds of preparer step.</summary>
    private const int PreparerKinds = 9;

    /// <summary>The largest number a step carries.</summary>
    private const int Choices = 60;

    /// <summary>The sources of a run.</summary>
    private const int Sources = 2;

    /// <summary>The sheets of a source.</summary>
    private const int Sheets = 6;

    /// <summary>The side of a tile.</summary>
    private const int TileSide = 4;

    /// <summary>The ways a surface is prepared.</summary>
    private const int SurfaceWays = 7;

    /// <summary>The beats waited for tiles to be drawn.</summary>
    private const int Beats = 2;

    /// <summary>Gets the steps of a run.</summary>
    private static Gen<Step[]> Steps { get; } = Gen.Select(Gen.Int[0, Choices], Gen.Int[0, Choices], Gen.Int[0, Choices], static (kind, first, second) => new Step(kind, first, second))
        .Array[1, MostSteps];

    /// <summary>Verifies any run of requests, invalidations and disposal is answered, and the scheduler comes to rest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRequests_ComeToRest()
    {
        var checkedCases = 0;
        await Gen.Select(FuzzSheetSource.Behaviours.Array[Sources], Steps, Gen.Int[0, SurfaceWays - 1], Gen.Int[1, Sources])
            .SampleAsync(
                async (behaviours, steps, surfaces, workers) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var scheduler = workers > 1
                        ? new RenderScheduler(Surfaces(surfaces), workers) { Logger = new RecordingLogger() }
                        : new RenderScheduler(Surfaces(surfaces));
                    return Refuses(scheduler) && await Schedule(scheduler, behaviours, steps);
                },
                iter: FuzzCounts.CostlyIterations,
                threads: 1);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies any run of visits, interruptions and time prepares neighbouring sheets without failing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyVisits_PrepareNeighbours()
    {
        var checkedCases = 0;
        Gen.Select(FuzzSheetSource.Behaviours.Array[Sources], Steps).Sample(
            (behaviours, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var clock = new VirtualClock();
                var state = new Pressures();
                using var preparer = new NeighbourPagePreparer(() => state.Busy, () => state.Pressed, NeighbourPagePreparer.DefaultDebounce, clock) { Logger = new RecordingLogger() };
                Visit(preparer, clock, state, behaviours, steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the renderer's own preparation of neighbouring sheets reaches the source once the reader rests.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRestingSheet_HasItsNeighboursPrepared()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Int[1 + 1, Sheets], Gen.Int[0, Sheets - 1], Gen.Int[1, Sources], Gen.Bool)
            .SampleAsync(
                async (sheets, sheet, workers, interrupted) =>
                {
                    _ = Interlocked.Increment(ref checkedCases);
                    using var renderer = new SheetRenderer(new CpuSurfaceFactory(), TileSide * TileSide * Choices, workers);
                    var source = new FuzzSheetSource(sheets, new(interrupted ? 1 : 0, 0, true));
                    renderer.Neighbours.Visit(source, sheet % sheets, 1);
                    return await Rests(renderer, source, interrupted);
                },
                iter: FuzzCounts.Common);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Common);
    }

    /// <summary>Waits for the renderer to prepare a neighbour, cutting the first try short when asked to.</summary>
    /// <param name="renderer">The renderer.</param>
    /// <param name="source">The sheets.</param>
    /// <param name="interrupted">Whether something on screen interrupts the first try.</param>
    /// <returns><see langword="true"/> when a neighbour was prepared, or memory was too short to try.</returns>
    private static async Task<bool> Rests(SheetRenderer renderer, FuzzSheetSource source, bool interrupted)
    {
        if (interrupted)
        {
            if (!await Condition.MetAsync(() => source.Pending > 0 || MemoryPressure.IsSystemHigh()))
            {
                return false;
            }

            renderer.Neighbours.Preempt();
            source.Finish(false);
        }

        return await Condition.MetAsync(() =>
        {
            source.Finish(false);
            return source.Asked > 0 || MemoryPressure.IsSystemHigh();
        });
    }

    /// <summary>Makes surfaces that are prepared as chosen.</summary>
    /// <param name="way">How: plain, prepared, refused, broken or cancelled.</param>
    /// <returns>The factory.</returns>
    private static IRenderSurfaceFactory Surfaces(int way) => way == 0
        ? new CpuSurfaceFactory()
        : new FakeSurfaceFactory((_, _) => way switch
        {
            SurfaceWays - 1 => throw new InvalidOperationException("No surface can be made."),
            SurfaceWays - (1 + 1) => throw new ObjectDisposedException(nameof(FakeSurfaceFactory)),
            _ => new PreparingSurface((_, _) => way switch
            {
                1 => true,
                1 + 1 => false,
                1 + 1 + 1 => throw new InvalidOperationException("The surface cannot be prepared."),
                _ => throw new ObjectDisposedException(nameof(PreparingSurface)),
            }),
        });

    /// <summary>Runs steps against a scheduler.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="behaviours">How each source answers.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when it came to rest.</returns>
    private static async Task<bool> Schedule(RenderScheduler scheduler, SourceBehaviour[] behaviours, Step[] steps)
    {
        var sources = Array.ConvertAll(behaviours, static behaviour => new FuzzSheetSource(Sheets, behaviour));
        var client = new RenderClient();
        var cancel = new CancellationTokenSource();
        var disposed = false;
        foreach (var step in steps)
        {
            var source = sources[step.First % Sources];
            var kind = step.Kind % SchedulerKinds;
            if (kind < RequestKinds)
            {
                Demand(scheduler, source, client, step, cancel.Token);
                continue;
            }

            switch (kind)
            {
                case 1 + 1 + 1 + 1:
                {
                    await cancel.CancelAsync();
                    cancel.Dispose();
                    cancel = new();
                    _ = client.Advance();
                    break;
                }

                case 1 + 1 + 1 + 1 + 1:
                {
                    source.Finish(step.Second % Sources == 0);
                    break;
                }

                case 1 + 1 + 1 + 1 + 1 + 1:
                {
                    source.Close();
                    break;
                }

                case SchedulerKinds - 1 when step.Second == 0:
                {
                    disposed = true;
                    scheduler.Dispose();
                    break;
                }

                default:
                {
                    _ = await Condition.HeldWithinAsync(() => scheduler.IsIdle && !scheduler.HasVisibleWork && (disposed || !scheduler.ShutdownToken.IsCancellationRequested), Beats);
                    break;
                }
            }
        }

        var rested = disposed || await Rest(scheduler, sources);
        cancel.Dispose();
        return rested;
    }

    /// <summary>Raises a released signal and releases a released semaphore, as a request racing a disposal does.</summary>
    /// <param name="scheduler">The scheduler named in the refusal.</param>
    /// <returns><see langword="true"/> when both were refused.</returns>
    private static bool Refuses(RenderScheduler scheduler)
    {
        var signal = new Signal<RxVoid>();
        RenderScheduler.Raise(signal, scheduler);
        signal.Dispose();
        var semaphore = new SemaphoreSlim(0);
        var released = RenderScheduler.TryRelease(semaphore, 1);
        semaphore.Dispose();
        var raised = false;
        Refusals.Allow(() =>
        {
            RenderScheduler.Raise(signal, scheduler);
            raised = true;
        });
        return released && !raised && !RenderScheduler.TryRelease(semaphore, 1) && RenderScheduler.DefaultWorkers > 0;
    }

    /// <summary>Asks for tiles, or withdraws what was asked.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="source">The source chosen.</param>
    /// <param name="client">The client.</param>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">The token of most requests.</param>
    private static void Demand(RenderScheduler scheduler, FuzzSheetSource source, RenderClient client, Step step, CancellationToken cancellationToken)
    {
        switch (step.Kind % SchedulerKinds)
        {
            case 0:
            {
                Refusals.Allow(() => scheduler.Request(Ask(source, client, step, cancellationToken)));
                break;
            }

            case 1:
            {
                RenderRequest[] batch = [.. Enumerable.Range(0, step.Second % TileSide).Select(index => Ask(source, client, step with { Second = step.Second + index }, cancellationToken))];
                Refusals.Allow(() => scheduler.RequestBatch(batch));
                break;
            }

            case 1 + 1:
            {
                scheduler.Invalidate(source.Id);
                scheduler.Invalidate(source.Id, source.Id + step.First);
                break;
            }

            default:
            {
                _ = scheduler.IsPending(Ask(source, client, step, cancellationToken).Key);
                Take(scheduler);
                break;
            }
        }
    }

    /// <summary>Waits for a scheduler to have nothing left to do, finishing what is waiting.</summary>
    /// <param name="scheduler">The scheduler.</param>
    /// <param name="sources">The sources.</param>
    /// <returns><see langword="true"/> when it came to rest, or only sheets that never get ready are left.</returns>
    private static async Task<bool> Rest(RenderScheduler scheduler, FuzzSheetSource[] sources)
    {
        var rested = await Condition.MetAsync(() =>
        {
            foreach (var source in sources)
            {
                source.Finish(false);
            }

            Take(scheduler);
            return scheduler.QueueLength == 0;
        });
        return rested;
    }

    /// <summary>Takes and releases every finished tile.</summary>
    /// <param name="scheduler">The scheduler.</param>
    private static void Take(RenderScheduler scheduler)
    {
        while (scheduler.TryTakeCompleted(out var tile))
        {
            tile.Surface.Dispose();
        }
    }

    /// <summary>Makes a request.</summary>
    /// <param name="source">The source.</param>
    /// <param name="client">The client.</param>
    /// <param name="step">The step, which places it and ranks it.</param>
    /// <param name="cancellationToken">The token of most requests.</param>
    /// <returns>The request.</returns>
    private static RenderRequest Ask(FuzzSheetSource source, RenderClient client, Step step, CancellationToken cancellationToken)
    {
        var column = step.Second % TileSide;
        var sheet = step.First % Sheets;
        RenderRequest request = new(
            new(source.Id, sheet, 1, 0, (short)column, 0),
            source,
            new(sheet, 1, column, 0),
            TileSide,
            TileSide,
            (RenderPriority)(step.Second % Sheets),
            client,
            client.Generation,
            SheetTone.None);
        return (step.First % SurfaceWays) switch
        {
            0 => request,
            1 => request with { CancellationToken = new(true) },
            _ => request with { CancellationToken = cancellationToken },
        };
    }

    /// <summary>Runs steps against a preparer on a virtual clock.</summary>
    /// <param name="preparer">The preparer.</param>
    /// <param name="clock">Its clock.</param>
    /// <param name="state">What it asks the app.</param>
    /// <param name="behaviours">How each source answers.</param>
    /// <param name="steps">The steps.</param>
    private static void Visit(NeighbourPagePreparer preparer, VirtualClock clock, Pressures state, SourceBehaviour[] behaviours, Step[] steps)
    {
        var sources = Array.ConvertAll(behaviours, static behaviour => new FuzzSheetSource(Sheets, behaviour));
        foreach (var step in steps)
        {
            var source = sources[step.First % Sources];
            switch (step.Kind % PreparerKinds)
            {
                case 0:
                {
                    preparer.Visit(source, step.Second % Sheets, 1);
                    _ = preparer.Latest.SubscribeSafe(static _ => { }, static _ => { });
                    break;
                }

                case 1:
                {
                    preparer.Preempt();
                    break;
                }

                case 1 + 1:
                {
                    state.Busy = step.Second % Sources == 0;
                    break;
                }

                case 1 + 1 + 1:
                {
                    state.Pressed = step.Second % Sheets == 0;
                    break;
                }

                case 1 + 1 + 1 + 1:
                {
                    source.Finish(step.Second % Sources == 0);
                    break;
                }

                case 1 + 1 + 1 + 1 + 1 when step.Second % Sheets == 0:
                {
                    preparer.Reset();
                    source.Close();
                    break;
                }

                case PreparerKinds - 1 when step.Second == 0:
                {
                    preparer.Dispose();
                    break;
                }

                default:
                {
                    clock.AdvanceBy(TimeSpan.FromMilliseconds(step.Second * TileSide));
                    break;
                }
            }
        }
    }

    /// <summary>What a preparer asks the app.</summary>
    private sealed class Pressures
    {
        /// <summary>Gets or sets a value indicating whether there is visible work.</summary>
        internal bool Busy { get; set; }

        /// <summary>Gets or sets a value indicating whether memory is short.</summary>
        internal bool Pressed { get; set; }
    }

    /// <summary>One step.</summary>
    /// <param name="Kind">What happens.</param>
    /// <param name="First">Chooses a source and a sheet.</param>
    /// <param name="Second">Chooses the rest.</param>
    private sealed record Step(int Kind, int First, int Second);
}
