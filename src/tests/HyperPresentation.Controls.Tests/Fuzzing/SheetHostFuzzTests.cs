// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes <see cref="SheetLayout"/>, <see cref="SheetRenderer"/>, <see cref="TileCache"/> disposal and the signals of <see cref="RenderScheduler"/>.</summary>
public sealed class SheetHostFuzzTests
{
    /// <summary>The most sheets a source holds.</summary>
    private const int MostSheets = 9;

    /// <summary>The smallest side of a sheet.</summary>
    private const float SmallestSide = 1;

    /// <summary>The largest side of a sheet.</summary>
    private const float LargestSide = 900;

    /// <summary>The largest scale.</summary>
    private const float LargestScale = 3;

    /// <summary>The widest viewport, space or margin.</summary>
    private const double Farthest = 2_000;

    /// <summary>The most sheets of a spread's row.</summary>
    private const int InSpread = 2;

    /// <summary>The documents a cache holds tiles of.</summary>
    private const int Documents = 3;

    /// <summary>The most tiles cached.</summary>
    private const int MostTiles = 12;

    /// <summary>The room a cache has, more than the tiles take.</summary>
    private const long Budget = 1_000_000;

    /// <summary>The scale key of the tiles.</summary>
    private const int Scale = 1024;

    /// <summary>The signals a scheduler ends.</summary>
    private const int BothSignals = 2;

    /// <summary>Gets the size of a sheet.</summary>
    private static Gen<SheetSize> Sizes { get; } = Gen.Select(
        Gen.Float[SmallestSide, LargestSide],
        Gen.Float[SmallestSide, LargestSide],
        static (width, height) => new SheetSize(width, height));

    /// <summary>Verifies that a measured and arranged layout follows its source and arrangement, matches them until forgotten, and refuses a sheet it does not hold.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Layout_AnySheets_FollowsTheSourceAndArrangement()
    {
        var arrangements = Enum.GetValues<SheetArrangement>();
        var checkedCases = 0;
        Gen.Select(
            Sizes.Array[0, MostSheets],
            Gen.Int[0, arrangements.Length - 1],
            Gen.Float[0, LargestScale],
            Gen.Double[0, Farthest],
            Gen.Double[0, Farthest],
            Gen.Bool).Sample(
            (sizes, arrangement, scale, spacing, viewport, gone) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var source = new ScriptedSource(sizes.Length) { Sizes = sizes };
                if (gone)
                {
                    source.MarkDisposed();
                }

                var options = new SheetLayoutOptions(arrangements[arrangement], scale, spacing, spacing, viewport);
                var layout = new SheetLayout();
                var fresh = layout.IsStale;
                layout.Measure(source, options.Arrangement);
                layout.Arrange(source, options);
                var held = Holds(layout, source, gone ? [] : sizes, options);
                layout.Forget();
                return fresh && held && layout.IsStale && !layout.Matches(source, options);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that forgetting a source drops its cached tiles alone, and that disposing the renderer disposes every tile it still holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Forget_AnyTiles_DropsOnlyThatSourcesAndDisposeDropsTheRest()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Documents - 1].Array[0, MostTiles], Gen.Int[0, Documents - 1]).Sample(
            (documents, forgotten) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                FakeSurface[] surfaces = [.. documents.Select(static _ => new FakeSurface(1))];
                bool held;
                TileCache cache;
                using (var renderer = new SheetRenderer(new FakeSurfaceFactory(static (_, _) => new FakeSurface(1)), Budget, 1))
                {
                    cache = renderer.Cache;
                    for (var i = 0; i < documents.Length; i++)
                    {
                        cache.Add(new(documents[i], i, Scale, 0, 0, 0), surfaces[i]);
                    }

                    renderer.Forget(forgotten);
                    held = renderer.Scheduler.IsIdle && !renderer.Collect() && cache.Count == documents.Count(one => one != forgotten);
                    for (var i = 0; i < documents.Length; i++)
                    {
                        held &= cache.Contains(new(documents[i], i, Scale, 0, 0, 0)) == (documents[i] != forgotten);
                        held &= surfaces[i].IsDisposed == (documents[i] == forgotten);
                    }
                }

                cache.Dispose();
                return held && cache.Count == 0 && cache.CurrentBytes == 0 && Array.TrueForAll(surfaces, static one => one.Disposals == 1);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that asking for visible tiles says visible work was asked for, that finished tiles are announced, and that both signals end with the scheduler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Signals_AnyRequests_AnnounceVisibleWorkAndFinishedTiles()
    {
        var checkedCases = 0;
        await Gen.Int[1, MostTiles].SampleAsync(
            async tiles =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var finished = new int[1];
                var wanted = new int[1];
                var ended = new int[1];
                using var source = new ScriptedSource(Documents);
                var client = new RenderClient();
                var scheduler = new RenderScheduler(new CpuSurfaceFactory());
                bool announced;

                // The subscriptions outlive the scheduler, so they hear it end.
                using var completed = scheduler.Completed.SubscribeSafe(_ => Interlocked.Increment(ref finished[0]), static _ => { }, () => Interlocked.Increment(ref ended[0]));
                using var visible = scheduler.VisibleWorkRequested.SubscribeSafe(_ => Interlocked.Increment(ref wanted[0]), static _ => { }, () => Interlocked.Increment(ref ended[0]));
                using (scheduler)
                {
                    for (var column = 0; column < tiles; column++)
                    {
                        var key = new TileKey(source.Id, 0, Scale, 0, (short)column, 0);
                        _ = scheduler.Request(new(key, source, new(0, 1, column, 0), 1, 1, RenderPriority.Visible, client, client.Generation, SheetTone.None));
                    }

                    announced = await Condition.MetAsync(() =>
                    {
                        while (scheduler.TryTakeCompleted(out var tile))
                        {
                            tile.Surface.Dispose();
                        }

                        return scheduler.IsIdle && Volatile.Read(ref finished[0]) > 0;
                    });
                }

                var over = await Condition.MetAsync(() => Volatile.Read(ref ended[0]) == BothSignals);
                return announced && over && wanted[0] > 0;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Tells whether an arranged layout follows its sheets.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="source">The source it was arranged for.</param>
    /// <param name="sizes">The sheets it should hold.</param>
    /// <param name="options">How it was arranged.</param>
    /// <returns>Whether it does.</returns>
    private static bool Holds(SheetLayout layout, ISheetSource source, SheetSize[] sizes, in SheetLayoutOptions options)
    {
        var row = options.Arrangement == SheetArrangement.Row;
        if (!Arranged(layout, source, options) || layout.Count != sizes.Length || layout.IsRow != row || !Refuses(layout, sizes.Length))
        {
            return false;
        }

        for (var i = 0; i < sizes.Length; i++)
        {
            var lead = row ? layout.BoundsOf(i).X : layout.RowTopOf(i);
            if (layout.SizeOf(i) != sizes[i] || !PainterRuns.Same(layout.LeadOf(i), lead))
            {
                return false;
            }
        }

        return RowsFollow(layout, sizes, options.Arrangement);
    }

    /// <summary>Tells whether a layout holds what it was arranged with and matches it.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="source">The source.</param>
    /// <param name="options">The options.</param>
    /// <returns>Whether it does.</returns>
    private static bool Arranged(SheetLayout layout, ISheetSource source, in SheetLayoutOptions options) =>
        ReferenceEquals(layout.Source, source) && layout.Options == options && layout.Matches(source, options) && !layout.IsStale;

    /// <summary>Tells whether the rows and the widest and tallest sheets follow the arrangement.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="sizes">The sheets.</param>
    /// <param name="arrangement">The arrangement.</param>
    /// <returns>Whether they do.</returns>
    private static bool RowsFollow(SheetLayout layout, SheetSize[] sizes, SheetArrangement arrangement) =>
        sizes.Length == 0 ? layout.RowCount == 0 && layout.MostInRow == 0 : RowsHold(layout, sizes, MostOf(arrangement, sizes.Length));

    /// <summary>Tells whether a layout's rows hold its sheets, with no row longer than allowed.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="sizes">The sheets, at least one.</param>
    /// <param name="most">The most sheets a row may have.</param>
    /// <returns>Whether they do.</returns>
    private static bool RowsHold(SheetLayout layout, SheetSize[] sizes, int most) =>
        layout.RowCount >= 1 && layout.RowCount <= sizes.Length && layout.MostInRow >= 1 && layout.MostInRow <= most
        && layout.WidestSheet.CompareTo(sizes.Max(static one => (double)one.Width)) == 0
        && layout.TallestSheet.CompareTo(sizes.Max(static one => (double)one.Height)) == 0
        && layout.WidestRow >= layout.WidestSheet;

    /// <summary>Gets the most sheets an arrangement may put in a row.</summary>
    /// <param name="arrangement">The arrangement.</param>
    /// <param name="count">The sheets.</param>
    /// <returns>The most.</returns>
    private static int MostOf(SheetArrangement arrangement, int count) => arrangement switch
    {
        SheetArrangement.Column => 1,
        SheetArrangement.Row or SheetArrangement.Wrapped => count,
        _ => Math.Min(InSpread, count),
    };

    /// <summary>Tells whether a layout refuses the sheets before and after the ones it holds.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="count">The sheets it holds.</param>
    /// <returns>Whether it does.</returns>
    private static bool Refuses(SheetLayout layout, int count) => Refused(layout, -1) && Refused(layout, count);

    /// <summary>Tells whether a sheet's size is refused.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="sheet">The sheet.</param>
    /// <returns>Whether it is.</returns>
    private static bool Refused(SheetLayout layout, int sheet)
    {
        try
        {
            _ = layout.SizeOf(sheet);
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
