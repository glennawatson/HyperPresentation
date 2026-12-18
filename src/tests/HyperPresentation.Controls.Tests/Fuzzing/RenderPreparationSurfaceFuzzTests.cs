// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="IRenderPreparationSurface"/> through a recording implementation the scheduler drives.</summary>
public sealed class RenderPreparationSurfaceFuzzTests
{
    /// <summary>The most tiles a case asks for.</summary>
    private const int MostTiles = 8;

    /// <summary>The sheets the source holds.</summary>
    private const int Sheets = 4;

    /// <summary>The side of a tile.</summary>
    private const int TileSide = 8;

    /// <summary>The scale key of the tiles.</summary>
    private const int Scale = 1024;

    /// <summary>Verifies that the scheduler prepares each asked tile once with its own request, delivers those that succeed and disposes those that fail.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Prepare_AnyOutcomes_DeliversThePreparedTilesAndDisposesTheRest()
    {
        var checkedCases = 0;
        await Gen.Bool.Array[1, MostTiles].SampleAsync(
            async outcomes =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var asked = new ConcurrentBag<int>();
                var made = new ConcurrentBag<RecordingSurface>();
                using var source = new ScriptedSource(Sheets);
                var factory = new FakeSurfaceFactory((_, _) =>
                {
                    var surface = new RecordingSurface(outcomes, asked);
                    made.Add(surface);
                    return surface;
                });
                using var scheduler = new RenderScheduler(factory);
                var client = new RenderClient();
                for (var column = 0; column < outcomes.Length; column++)
                {
                    _ = scheduler.Request(new(
                        new TileKey(source.Id, 0, Scale, 0, (short)column, 0),
                        source,
                        new SheetRender(0, 1, column, 0),
                        TileSide,
                        TileSide,
                        RenderPriority.Visible,
                        client,
                        client.Generation,
                        SheetTone.None));
                }

                var delivered = 0;
                var idle = await Condition.MetAsync(() =>
                {
                    while (scheduler.TryTakeCompleted(out var tile))
                    {
                        delivered++;
                        tile.Surface.Dispose();
                    }

                    return scheduler.IsIdle && made.Count == outcomes.Length;
                });
                return idle && delivered == outcomes.Count(static ok => ok) && asked.Order().SequenceEqual(Enumerable.Range(0, outcomes.Length))
                    && made.All(static surface => surface.IsDisposed);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>A surface that records which tile it was asked to prepare.</summary>
    /// <param name="outcomes">Whether each column's preparation succeeds.</param>
    /// <param name="asked">The columns asked for.</param>
    private sealed class RecordingSurface(bool[] outcomes, ConcurrentBag<int> asked) : IRenderPreparationSurface
    {
        /// <summary>Whether the surface was disposed, as one or nothing.</summary>
        private int _disposed;

        /// <inheritdoc/>
        public int Width => TileSide;

        /// <inheritdoc/>
        public int Height => TileSide;

        /// <inheritdoc/>
        public long ByteSize => 1;

        /// <summary>Gets a value indicating whether the surface was disposed.</summary>
        internal bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        /// <inheritdoc/>
        public bool Prepare(in RenderRequest request, CancellationToken cancellationToken)
        {
            asked.Add(request.Key.Column);
            return outcomes[request.Key.Column];
        }

        /// <inheritdoc/>
        public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => false;

        /// <inheritdoc/>
        public void Dispose() => _ = Interlocked.Exchange(ref _disposed, 1);
    }
}
