// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Makes areas from pairs of points and finds the newest cached entry, with anything on or off a list and a sheet.</summary>
public sealed class SheetHelperFuzzTests
{
    /// <summary>The largest coordinate generated.</summary>
    private const int Far = 100;

    /// <summary>Gets a point, on a sheet or off them all.</summary>
    private static Gen<SheetPoint> Points { get; } = Gen.Select(Gen.Int[-1, 1], Gen.Int[0, Far], Gen.Int[0, Far], static (sheet, x, y) => new SheetPoint(sheet, x, y));

    /// <summary>Verifies an area between two points on one sheet covers both, and any other pair gives no usable area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPoints_GiveTheAreaBetweenThem()
    {
        var checkedCases = 0;
        Gen.Select(Points, Points).Sample(
            (start, end) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var area = SheetArea.Between(start, end);
                var between = new SheetArea(start.Sheet, Math.Min(start.X, end.X), Math.Min(start.Y, end.Y), Math.Abs(start.X - end.X), Math.Abs(start.Y - end.Y));
                return !start.IsOnSheet || start.Sheet != end.Sheet ? !area.IsUsable : area == between;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a source saying nothing about preparing its neighbours is ready at once and warms up nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySheet_OfABareSource_IsReadyAtOnce()
    {
        var checkedCases = 0;
        await Gen.Select(Gen.Int, Gen.Int[0, Far]).SampleAsync(
            async (sheet, offset) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return await ReadsAsBare(new BareSource(Far), sheet, offset);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a node is given back only while it is still in a list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNode_IsGivenBackOnlyWhileListed()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Bool, Gen.Bool).Sample(
            (value, given, removed) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var list = new LinkedList<int>();
                var node = list.AddFirst(value);
                if (removed)
                {
                    list.Remove(node);
                }

                return TileCache.StillListed(given ? node : null) == (given && !removed ? node : null);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Asks a source what it says about preparing its neighbours.</summary>
    /// <param name="source">The source.</param>
    /// <param name="sheet">The sheet.</param>
    /// <param name="offset">The offset of the part prepared.</param>
    /// <returns><see langword="true"/> when it is ready at once and warms up nothing.</returns>
    private static async Task<bool> ReadsAsBare(ISheetSource source, int sheet, int offset)
    {
        _ = await source.Prepare(sheet).FirstAsync();
        return !source.PreparesNeighbours && !source.PrepareAhead(new(sheet, 1, offset, offset), CancellationToken.None);
    }

    /// <summary>A source that answers only what a source must.</summary>
    /// <param name="Side">The side of its sheet.</param>
    private sealed record BareSource(int Side) : ISheetSource
    {
        /// <inheritdoc/>
        public int Id => Side;

        /// <inheritdoc/>
        public int SheetCount => 1;

        /// <inheritdoc/>
        public bool IsDisposed => false;

        /// <inheritdoc/>
        public SheetSize SizeOf(int sheet) => new(Side, Side);

        /// <inheritdoc/>
        public bool Render(in SheetRender render, RenderTarget target) => false;
    }
}
