// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the surface table against a plain model over any run of lookups, new frames and removals of idle tiles: a lookup gives the
/// tile it gave before until the tile is let go, a tile is let go exactly when no recent enough frame asked for it, and every tile let
/// go is disposed once.
/// </summary>
public sealed class SurfaceTableFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 80;

    /// <summary>The number of keys, few so lookups repeat.</summary>
    private const int Keys = 6;

    /// <summary>The most frames a removal lets a tile go unasked.</summary>
    private const int MostFrames = 4;

    /// <summary>How often a step is a lookup, against one for each of the others.</summary>
    private const int LookWeight = 5;

    /// <summary>What a step does.</summary>
    private enum StepKind
    {
        /// <summary>Looks a tile up.</summary>
        Look = 0,

        /// <summary>Starts the next frame.</summary>
        NextFrame = 1,

        /// <summary>Lets go of idle tiles.</summary>
        RemoveIdle = 2,

        /// <summary>Lets go of the tiles of the even keys.</summary>
        RemoveEven = 3,
    }

    /// <summary>Gets one step: what it does, and the key or number of frames it works with.</summary>
    private static Gen<StepRecord> Steps { get; } = Gen.Select(
        Gen.Frequency((LookWeight, Gen.Const(StepKind.Look)), (1, Gen.Const(StepKind.NextFrame)), (1, Gen.Const(StepKind.RemoveIdle)), (1, Gen.Const(StepKind.RemoveEven))),
        Gen.Int[0, Keys - 1],
        Gen.Int[1, MostFrames],
        static (kind, key, frames) => new StepRecord(kind, key, frames));

    /// <summary>Verifies the table's promises against the model after every step of any run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRun_MatchesTheModel()
    {
        var checkedCases = 0;
        Steps.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return new TableModel().Run(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>A table with the plain model it is checked against.</summary>
    private sealed class TableModel
    {
        /// <summary>The number the remainder of a key is taken by when the even keys are removed.</summary>
        private const int Parity = 2;

        /// <summary>Makes the tiles.</summary>
        private readonly FakeSurfaceFactory _factory = new(static (_, _) => new FakeSurface(1));

        /// <summary>The table under test.</summary>
        private readonly SurfaceTable<GlyphKey> _table = new();

        /// <summary>The frame each kept key was last asked for in.</summary>
        private readonly Dictionary<int, int> _lastFrame = [];

        /// <summary>The tile each kept key has been given.</summary>
        private readonly Dictionary<int, IRenderSurface> _tiles = [];

        /// <summary>The number of the frame being drawn.</summary>
        private int _frame;

        /// <summary>Runs the steps, checking the table after each.</summary>
        /// <param name="steps">The steps.</param>
        /// <returns><see langword="true"/> when every check held.</returns>
        internal bool Run(StepRecord[] steps)
        {
            foreach (var step in steps)
            {
                if (!Apply(step) || _table.Count != _tiles.Count || !TilesAreAliveOnlyWhileKept())
                {
                    return false;
                }
            }

            _table.Clear();
            return _table.Count == 0 && Array.TrueForAll(_factory.Made, static tile => ((FakeSurface)tile).Disposals == 1);
        }

        /// <summary>Applies one step to the table and the model.</summary>
        /// <param name="step">The step.</param>
        /// <returns><see langword="true"/> when the table did what the model says.</returns>
        private bool Apply(StepRecord step)
        {
            switch (step.Kind)
            {
                case StepKind.Look:
                {
                    return Look(step.Key);
                }

                case StepKind.NextFrame:
                {
                    _table.NextFrame();
                    _frame++;
                    return true;
                }

                case StepKind.RemoveIdle:
                {
                    int[] idle = [.. _lastFrame.Where(pair => pair.Value <= _frame - step.Frames).Select(static pair => pair.Key)];
                    return _table.RemoveIdle(step.Frames) == idle.Length && Forget(idle);
                }

                default:
                {
                    int[] even = [.. _tiles.Keys.Where(static key => key % Parity == 0)];
                    return _table.RemoveWhere(0U, static (found, remainder) => found.Color % Parity == remainder) == even.Length && Forget(even);
                }
            }
        }

        /// <summary>Looks a tile up, and checks it is the tile given before, or a live new one.</summary>
        /// <param name="key">The key.</param>
        /// <returns><see langword="true"/> when it is.</returns>
        private bool Look(int key)
        {
            var tile = _table.Get(_factory, new(GlyphKind.Dot, 1, 1, (uint)key), new(1, 1), static (_, in _) => true);

            // Every made tile takes one byte, so the bytes held count the tiles.
            if (_table.Bytes != _table.Count)
            {
                return false;
            }

            var same = _tiles.TryGetValue(key, out var earlier) ? ReferenceEquals(earlier, tile) : !((FakeSurface)tile).IsDisposed;
            _tiles[key] = tile;
            _lastFrame[key] = _frame;
            return same;
        }

        /// <summary>Forgets the tiles the table let go, checking each was disposed once.</summary>
        /// <param name="keys">The keys let go.</param>
        /// <returns><see langword="true"/> when every tile let go was disposed once.</returns>
        private bool Forget(int[] keys)
        {
            var disposedOnce = true;
            foreach (var key in keys)
            {
                disposedOnce &= ((FakeSurface)_tiles[key]).Disposals == 1;
                _ = _tiles.Remove(key);
                _ = _lastFrame.Remove(key);
            }

            return disposedOnce;
        }

        /// <summary>Checks the tiles the model keeps are alive and every other tile made is disposed once.</summary>
        /// <returns><see langword="true"/> when they are.</returns>
        private bool TilesAreAliveOnlyWhileKept()
        {
            foreach (var tile in _factory.Made)
            {
                if (((FakeSurface)tile).Disposals != (_tiles.ContainsValue(tile) ? 0 : 1))
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="Key">The key a lookup asks for.</param>
    /// <param name="Frames">The frames a removal lets a tile go unasked.</param>
    private sealed record StepRecord(StepKind Kind, int Key, int Frames);
}
