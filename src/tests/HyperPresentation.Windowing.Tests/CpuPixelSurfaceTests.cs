// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the CPU surface once it has been disposed, or written with nothing to write it.</summary>
public sealed class CpuPixelSurfaceTests
{
    /// <summary>The width and height of the surface.</summary>
    private const int Side = 4;

    /// <summary>The most writes and takes in a run.</summary>
    private const int MostChanges = 12;

    /// <summary>The number of threads that lease the same surface at once.</summary>
    private const int Leasers = 4;

    /// <summary>The kinds of step the model test takes: two that lease, one that ends a lease and one that disposes.</summary>
    private const int StepKinds = 4;

    /// <summary>The step that ends a lease.</summary>
    private const int EndStep = 2;

    /// <summary>The most steps the model test takes in one run.</summary>
    private const int MostSteps = 40;

    /// <summary>The number of leases each thread takes, enough that the threads run at the same time and a take has to try again.</summary>
    private const int LeasesEach = 500_000;

    /// <summary>Verifies that a disposed surface refuses to be read or written, and disposing twice is harmless.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ADisposedSurface_RefusesAccess()
    {
        var surface = new CpuPixelSurface(Side, Side);
        var version = surface.Version;

        surface.Dispose();
        var gone = surface.IsGone;
        surface.Dispose();

        await Assert.That(gone).IsTrue();
        await Assert.That(surface.Version).IsEqualTo(version + 1);
        await Assert.That(() => surface.Pixels.Length).Throws<ObjectDisposedException>();
        await Assert.That(() => surface.Write(0, static (_, in _) => true)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies that a surface counts as changed when it is new or was written since the change was last taken, and only then.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfWritesAndTakes_ReportsEachChangeOnce()
    {
        var checkedCases = 0;
        Gen.Bool.Array[0, MostChanges].Sample(
            writes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var surface = new CpuPixelSurface(Side, Side);
                var changed = true;
                foreach (var write in writes)
                {
                    if (write)
                    {
                        _ = surface.Write(0, static (_, in _) => true);
                        changed = true;
                        continue;
                    }

                    if (surface.TakeDirty() != changed)
                    {
                        return false;
                    }

                    changed = false;
                }

                return surface.TakeDirty() == changed;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a missing writer is refused and a surface that is written again works out its opacity again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_RefusesAMissingWriter_AndOpacityFollowsTheWrite()
    {
        using var surface = new CpuPixelSurface(Side, Side);

        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        var opaque = surface.IsOpaque;
        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Clear();
            return true;
        });

        await Assert.That(() => surface.Write(0, null!)).Throws<ArgumentNullException>();
        await Assert.That(opaque).IsTrue();
        await Assert.That(surface.IsOpaque).IsFalse();
    }

    /// <summary>Verifies that a lease gives the pixels, the surface stays usable and ending the lease changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryLease_LiveSurface_GivesThePixels()
    {
        using var surface = new CpuPixelSurface(Side, Side);

        var length = LeasedLength(surface);

        await Assert.That(length).IsEqualTo(Side * Side * sizeof(uint));
        await Assert.That(surface.IsGone).IsFalse();
        await Assert.That(surface.Pixels.Length).IsEqualTo(length);
    }

    /// <summary>Verifies that a disposed surface gives no lease, and that a lease taken before the disposal keeps the pixels until it ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhileLeased_KeepsThePixelsUntilTheLeaseEnds()
    {
        var surface = new CpuPixelSurface(Side, Side);

        var intact = LeasedPixelsSurviveDispose(surface);
        var leasedAfter = surface.TryLease(out _);

        await Assert.That(intact).IsTrue();
        await Assert.That(leasedAfter).IsFalse();
        await Assert.That(surface.IsGone).IsTrue();
    }

    /// <summary>Verifies that a writer running when the surface is disposed finishes on pixels that are still its own.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhileWriting_LetsTheWriterFinish()
    {
        var surface = new CpuPixelSurface(Side, Side);

        var written = surface.Write(surface, static (target, in self) =>
        {
            self.Dispose();
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });

        await Assert.That(written).IsTrue();
        await Assert.That(surface.IsGone).IsTrue();
    }

    /// <summary>Verifies that no lease is taken once the pixels went back to the pool, which is a count of zero holders.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryTakeLease_NoHolders_IsRefused()
    {
        var holders = 0;

        var taken = CpuPixelSurface.TryTakeLease(ref holders);

        await Assert.That(taken).IsFalse();
        await Assert.That(holders).IsEqualTo(0);
    }

    /// <summary>Verifies that for any count of holders above zero a lease is taken and adds one holder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryTakeLease_AnyHolders_AddsOne()
    {
        var checkedCases = 0;
        Gen.Int[1, int.MaxValue - 1].Sample(
            holders =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var count = holders;
                return CpuPixelSurface.TryTakeLease(ref count) && count == holders + 1;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies that threads taking and giving back holds on one count at the same time never lose or invent a holder, which also
    /// makes a take retry when another thread changes the count under it.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryTakeLease_FromManyThreads_NeverLosesAHolder()
    {
        var holders = new[] { 1 };
        var takers = new Task<int>[Leasers];
        for (var i = 0; i < Leasers; i++)
        {
            // A thread of its own each, so a busy thread pool cannot run the takers one after another.
            takers[i] = Task.Factory.StartNew(
                static state => TakeAndGiveBack((int[])state!),
                holders,
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
        }

        var refused = await Task.WhenAll(takers);

        await Assert.That(refused.Sum()).IsEqualTo(0);
        await Assert.That(holders[0]).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies that for any order of leases, ends and disposal, a lease is given exactly while the surface is not disposed, the leased
    /// pixels are never blanked by another surface made meanwhile, and the surface ends gone.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOrderOfLeasesAndDisposal_FollowsTheModel()
    {
        var checkedCases = 0;
        Gen.Int[0, StepKinds - 1].Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return FollowsTheModel(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that threads leasing and ending leases on one surface while another disposes it never see pixels that were reused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LeasesOnManyThreads_RaceWithDisposal_NeverSeeReusedPixels()
    {
        var surface = new CpuPixelSurface(Side, Side);
        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        var torn = new int[1];
        using var stop = new CancellationTokenSource();
        var churn = Task.Run(() => ChurnSurfaces(stop.Token));
        var leasers = new Task[Leasers];
        for (var i = 0; i < Leasers; i++)
        {
            leasers[i] = Task.Run(() => LeaseUntilGone(surface, torn));
        }

        await Task.Yield();
        surface.Dispose();
        await Task.WhenAll(leasers);
        await stop.CancelAsync();
        await churn;

        await Assert.That(torn[0]).IsEqualTo(0);
        await Assert.That(surface.IsGone).IsTrue();
    }

    /// <summary>Takes a hold on a count and gives it back, over and over, while other threads do the same.</summary>
    /// <param name="holders">The count of holders in its only element, which never reaches zero because the test holds one.</param>
    /// <returns>How many times a hold was refused, which is never.</returns>
    private static int TakeAndGiveBack(int[] holders)
    {
        var refused = 0;
        for (var i = 0; i < LeasesEach; i++)
        {
            if (CpuPixelSurface.TryTakeLease(ref holders[0]))
            {
                _ = Interlocked.Decrement(ref holders[0]);
            }
            else
            {
                refused++;
            }
        }

        return refused;
    }

    /// <summary>Leases the pixels of a surface and says how many bytes there are.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The bytes leased, or -1 when no lease was given.</returns>
    private static int LeasedLength(CpuPixelSurface surface)
    {
        if (!surface.TryLease(out var pixels))
        {
            return -1;
        }

        var length = pixels.Length;
        surface.EndLease();
        return length;
    }

    /// <summary>Fills a surface, leases its pixels, disposes it, makes another surface that could take the array back and checks the leased pixels.</summary>
    /// <param name="surface">The surface, which is disposed.</param>
    /// <returns><see langword="true"/> when the lease was given and the pixels still hold what was written.</returns>
    private static bool LeasedPixelsSurviveDispose(CpuPixelSurface surface)
    {
        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        if (!surface.TryLease(out var pixels))
        {
            return false;
        }

        surface.Dispose();

        // A new surface starts clear, so it would blank the leased pixels if the pool had handed it their array.
        using var other = new CpuPixelSurface(Side, Side);
        var intact = pixels.IndexOfAnyExcept(byte.MaxValue) < 0 && pixels.Length == Side * Side * sizeof(uint);
        surface.EndLease();
        return intact;
    }

    /// <summary>Runs steps against a surface and a model of it: 0 and 1 lease, 2 ends a lease, 3 disposes.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when the surface agreed with the model at every step.</returns>
    private static bool FollowsTheModel(int[] steps)
    {
        var surface = new CpuPixelSurface(Side, Side);
        _ = surface.Write(0, static (target, in _) =>
        {
            target.Pixels.Fill(byte.MaxValue);
            return true;
        });
        var leases = 0;
        var disposed = false;
        foreach (var step in steps)
        {
            var agreed = step switch
            {
                0 or 1 => TakesLease(surface, disposed, ref leases),
                EndStep => EndsLease(surface, ref leases),
                _ => Disposes(surface, ref disposed),
            };

            if (!agreed)
            {
                return false;
            }
        }

        while (leases > 0)
        {
            surface.EndLease();
            leases--;
        }

        surface.Dispose();
        return surface.IsGone;
    }

    /// <summary>Takes a lease and checks the surface gave it exactly when it is not disposed.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="disposed">Whether the model says the surface is disposed.</param>
    /// <param name="leases">The leases the model says are out, which grows by one for a lease given.</param>
    /// <returns><see langword="true"/> when the surface agreed with the model and the pixels held what was written.</returns>
    private static bool TakesLease(CpuPixelSurface surface, bool disposed, ref int leases)
    {
        var leased = surface.TryLease(out var pixels);
        if (leased != !disposed)
        {
            return false;
        }

        if (!leased)
        {
            return true;
        }

        leases++;
        return pixels.IndexOfAnyExcept(byte.MaxValue) < 0;
    }

    /// <summary>Ends a lease when the model has one out.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="leases">The leases the model says are out, which shrinks by one.</param>
    /// <returns><see langword="true"/> always.</returns>
    private static bool EndsLease(CpuPixelSurface surface, ref int leases)
    {
        if (leases > 0)
        {
            surface.EndLease();
            leases--;
        }

        return true;
    }

    /// <summary>Disposes the surface and checks that it says it is gone.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="disposed">The model's flag, which becomes <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the surface says it is gone.</returns>
    private static bool Disposes(CpuPixelSurface surface, ref bool disposed)
    {
        surface.Dispose();
        disposed = true;
        return surface.IsGone;
    }

    /// <summary>Takes and ends leases on a surface until it is disposed, checking the pixels every time.</summary>
    /// <param name="surface">The surface.</param>
    /// <param name="torn">Counts, in its only element, the leases whose pixels were not what was written.</param>
    private static void LeaseUntilGone(CpuPixelSurface surface, int[] torn)
    {
        for (var i = 0; i < LeasesEach; i++)
        {
            if (!surface.TryLease(out var pixels))
            {
                return;
            }

            if (pixels.IndexOfAnyExcept(byte.MaxValue) >= 0)
            {
                _ = Interlocked.Increment(ref torn[0]);
            }

            surface.EndLease();
        }
    }

    /// <summary>Makes and disposes surfaces of the same size, which clear whatever pooled array they get, until told to stop.</summary>
    /// <param name="stop">Ends the loop.</param>
    private static void ChurnSurfaces(CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            using var surface = new CpuPixelSurface(Side, Side);
        }
    }
}
