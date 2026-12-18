// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

using CsCheck;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Verifies what takes the place of a lost backend, and that an app's surface factory still works afterwards.</summary>
public sealed class BackendRecoveryTests
{
    /// <summary>The width and height of the frames and tiles.</summary>
    private const int Side = 2;

    /// <summary>The minutes after which earlier losses are forgotten.</summary>
    private const int QuietSeconds = 60;

    /// <summary>The most losses a fuzzed run has.</summary>
    private const int MostSteps = 12;

    /// <summary>Verifies the new backend is of the lost kind, and the CPU when the GPU gives another kind or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Replace_KeepsTheKindOrFallsBackToTheCpu()
    {
        var recovery = new BackendRecovery();
        var lost = new FakeBackend(RenderBackendKind.Vulkan);
        var other = new FakeBackend(RenderBackendKind.Direct3D11);

        var same = recovery.Replace(lost, new FakeBackend(RenderBackendKind.Vulkan), static made => made, static _ => new FakeBackend(RenderBackendKind.Cpu));
        var wrong = recovery.Replace(same, other, static made => made, static _ => new FakeBackend(RenderBackendKind.Cpu));
        var none = new BackendRecovery().Replace(
            new FakeBackend(RenderBackendKind.Metal),
            0,
            static _ => null,
            static _ => new FakeBackend(RenderBackendKind.Cpu));

        await Assert.That(lost.IsAlive).IsFalse();
        await Assert.That(same.Kind).IsEqualTo(RenderBackendKind.Vulkan);
        await Assert.That(wrong.Kind).IsEqualTo(RenderBackendKind.Cpu);
        await Assert.That(other.IsAlive).IsFalse();
        await Assert.That(none.Kind).IsEqualTo(RenderBackendKind.Cpu);
    }

    /// <summary>Verifies that for any spacing of losses, the CPU takes over only after too many close together.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRunOfLosses_UsesTheCpuOnlyWhenTheyComeCloseTogether()
    {
        var checkedCases = 0;
        Gen.Int[0, QuietSeconds + QuietSeconds].Array[1, MostSteps].Sample(
            gaps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var clock = new SteppedClock();
                var recovery = new BackendRecovery(clock);
                var close = 0;
                foreach (var gap in gaps)
                {
                    clock.Advance(TimeSpan.FromSeconds(gap));
                    close = close > 0 && gap < QuietSeconds ? close + 1 : 1;
                    var next = recovery.Replace(
                        new FakeBackend(RenderBackendKind.Vulkan),
                        0,
                        static _ => new FakeBackend(RenderBackendKind.Vulkan),
                        static _ => new FakeBackend(RenderBackendKind.Cpu));
                    if ((next.Kind == RenderBackendKind.Cpu) != (close > BackendRecovery.MostGpuLosses))
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies the CPU backend draws the tiles of the Vulkan backend's factory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CpuBackend_DrawsTheTilesOfTheVulkanFactory()
    {
        IRenderSurfaceFactory[] factories = [new VulkanSurfaceFactory(new ConcurrentQueue<VulkanRetired>())];
        var drawn = new List<uint>();
        uint[] shown = [];
        using var cpu = new CpuRenderBackend((pixels, _, _) => shown = [BitConverter.ToUInt32(pixels)]);
        cpu.Resize(new(Side, Side));
        foreach (var factory in factories)
        {
            using var tile = factory.Create(Side, Side);
            _ = tile.Write(byte.MaxValue, static (target, in value) =>
            {
                target.Pixels.Fill(value);
                return true;
            });
            using (var pass = cpu.BeginFrame())
            {
                pass.Clear(0);
                pass.DrawSurface(tile, new(0, 0, Side, Side), smooth: false);
            }

            drawn.AddRange(shown);
        }

        await Assert.That(drawn.Count).IsEqualTo(factories.Length);
        await Assert.That(drawn.TrueForAll(static pixel => pixel == uint.MaxValue)).IsTrue();
    }

    /// <summary>A backend that only says what kind it is and whether it was disposed.</summary>
    /// <param name="kind">The kind.</param>
    private sealed class FakeBackend(RenderBackendKind kind) : IRenderBackend
    {
        /// <inheritdoc/>
        public RenderBackendKind Kind => kind;

        /// <inheritdoc/>
        public IRenderSurfaceFactory Surfaces => throw new NotSupportedException();

        /// <inheritdoc/>
        public bool IsAlive { get; private set; } = true;

        /// <inheritdoc/>
        public void Resize(in SurfaceSize size) => throw new NotSupportedException();

        /// <inheritdoc/>
        public IFramePass BeginFrame() => throw new NotSupportedException();

        /// <inheritdoc/>
        public void Dispose() => IsAlive = false;
    }

    /// <summary>A clock that moves only when told to.</summary>
    private sealed class SteppedClock : TimeProvider
    {
        /// <summary>The time passed.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Moves the clock on.</summary>
        /// <param name="by">How far.</param>
        internal void Advance(TimeSpan by) => _ticks += by.Ticks;
    }
}
