// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks the tile cache over any run of adds, lookups, removals and budget changes. Which tile the second-chance eviction picks
/// is its own choice, so the checks are what any choice must keep: the bytes it counts are the surfaces it holds, it disposes each
/// surface it lets go exactly once and never one it holds, it stays within its budget, and it keeps what it has no reason to drop.
/// </summary>
public sealed class TileCacheFuzzTests
{
    /// <summary>The most steps in one run.</summary>
    private const int MostSteps = 40;

    /// <summary>The documents, pages, scales, tones, columns and rows a key is drawn from, kept small so keys repeat.</summary>
    private const int Few = 3;

    /// <summary>The largest budget.</summary>
    private const int MostBudget = 120;

    /// <summary>The share of the budget previews may hold, as a divisor, from the cache's documentation: half.</summary>
    private const int PreviewShare = 2;

    /// <summary>What a step does.</summary>
    private enum StepKind
    {
        /// <summary>Adds a tile.</summary>
        Add = 0,

        /// <summary>Looks a tile up.</summary>
        Get = 1,

        /// <summary>Removes a document.</summary>
        RemoveDocument = 2,

        /// <summary>Removes a page.</summary>
        RemovePage = 3,

        /// <summary>Removes a page under either of two documents.</summary>
        RemovePageOfEither = 4,

        /// <summary>Removes every tile.</summary>
        Clear = 5,

        /// <summary>Changes the budget.</summary>
        Budget = 6,

        /// <summary>Looks every added tile up, so each one still cached counts as used.</summary>
        GetEvery = 7,
    }

    /// <summary>Gets a tile key from a small set, previews among them.</summary>
    private static Gen<TileKey> Keys { get; } = Gen.Select(
        Gen.Int[0, Few - 1],
        Gen.Int[0, Few - 1],
        Gen.Int[0, 1],
        Gen.Int[0, 1],
        Gen.Int[-1, Few - 1],
        Gen.Int[0, Few - 1],
        static (document, sheet, scale, tone, column, row) => column < 0 ? TileKey.Preview(document, sheet, tone) : new TileKey(document, sheet, scale, tone, (short)column, (short)row));

    /// <summary>Gets a size or budget: mostly small, sometimes larger than any budget.</summary>
    private static Gen<int> Sizes { get; } = Gen.Frequency((FuzzCounts.Common, Gen.Int[1, MostBudget / Few]), (FuzzCounts.Rare, Gen.Int[1, MostBudget + MostBudget]));

    /// <summary>Gets one step.</summary>
    private static Gen<Step> Steps { get; } = Gen.Select(Gen.Enum<StepKind>(), Keys, Gen.Int[0, Few - 1], Sizes, static (kind, key, other, size) => new Step(kind, key, other, size));

    /// <summary>Verifies the cache's promises after every step of any run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheCachesPromises()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostBudget], Steps.Array[0, MostSteps]).Sample(
            (budget, steps) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return Run(budget, steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a budget of nothing, given or set, is refused, and a missing surface is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoBudgetOrSurface_IsRefused()
    {
        using var cache = new TileCache(1);

        await Assert.That(static () => new TileCache(AtRunTime.Value(0))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => cache.BudgetBytes = AtRunTime.Value(-1)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => cache.Add(default, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that keys are equal, and hash alike, exactly when every one of their parts is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TileKey_EqualityCountsEveryPart() =>
        await Assert.That(static () => Keys.Equality(static fields => fields
            .Compared(static (key, value) => key with { SourceId = value }, Gen.Int)
            .Compared(static (key, value) => key with { Sheet = value }, Gen.Int)
            .Compared(static (key, value) => key with { ScaleKey = value }, Gen.Int)
            .Compared(static (key, value) => key with { ToneId = value }, Gen.Int)
            .Compared(static (key, value) => key with { Column = value }, Gen.Short)
            .Compared(static (key, value) => key with { Row = value }, Gen.Short))).ThrowsNothing();

    /// <summary>Runs the steps and checks the cache after each.</summary>
    /// <param name="budget">The starting budget.</param>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every check held.</returns>
    private static bool Run(int budget, Step[] steps)
    {
        using var cache = new TileCache(budget);
        var latest = new Dictionary<TileKey, FakeSurface>();
        var every = new List<FakeSurface>();
        foreach (var step in steps)
        {
            if (!Apply(cache, latest, every, step) || !Consistent(cache, latest, every) || !CoversMatchesContains(cache, step.Key))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Runs one step and checks what that step promises.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="latest">The latest surface added for each key.</param>
    /// <param name="every">Every surface added.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when the step kept its promise.</returns>
    private static bool Apply(TileCache cache, Dictionary<TileKey, FakeSurface> latest, List<FakeSurface> every, in Step step)
    {
        var before = Held(latest);
        switch (step.Kind)
        {
            case StepKind.Add:
            {
                var surface = new FakeSurface(step.Size);
                every.Add(surface);
                latest[step.Key] = surface;
                cache.Add(step.Key, surface);

                // A tile that fits its share is kept over the tiles already there.
                var share = step.Key.IsPreview ? cache.BudgetBytes / PreviewShare : cache.BudgetBytes;
                return step.Size > share || cache.Contains(step.Key);
            }

            case StepKind.Get:
            {
                var found = cache.TryGet(step.Key, out var surface);
                return found == before.Contains(step.Key) && (!found || ReferenceEquals(surface, latest[step.Key]));
            }

            case StepKind.GetEvery:
            {
                return latest.Keys.Count(key => cache.TryGet(key, out _)) == before.Count;
            }

            case StepKind.Clear:
            {
                cache.Clear();
                return cache.Count == 0;
            }

            case StepKind.Budget:
            {
                cache.BudgetBytes = step.Size;
                return true;
            }

            default:
            {
                Remove(cache, step);
                var removal = step;
                return before.Where(key => !Removes(removal, key)).All(key => cache.Contains(key));
            }
        }
    }

    /// <summary>Runs a removal step.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="step">The step.</param>
    private static void Remove(TileCache cache, in Step step)
    {
        if (step.Kind == StepKind.RemoveDocument)
        {
            cache.RemoveDocument(step.Key.SourceId);
        }
        else if (step.Kind == StepKind.RemovePage)
        {
            cache.RemovePage(step.Key.SourceId, step.Key.Sheet);
        }
        else
        {
            cache.RemovePage(step.Key.SourceId, step.Other, step.Key.Sheet);
        }
    }

    /// <summary>Tells whether a removal step takes a key.</summary>
    /// <param name="step">The step.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the step removes it.</returns>
    private static bool Removes(in Step step, TileKey key) => step.Kind switch
    {
        StepKind.RemoveDocument => key.SourceId == step.Key.SourceId,
        StepKind.RemovePage => key.SourceId == step.Key.SourceId && key.Sheet == step.Key.Sheet,
        _ => (key.SourceId == step.Key.SourceId || key.SourceId == step.Other) && key.Sheet == step.Key.Sheet,
    };

    /// <summary>Gets the keys whose latest surface is still held, which is not yet disposed.</summary>
    /// <param name="latest">The latest surface added for each key.</param>
    /// <returns>The keys.</returns>
    private static HashSet<TileKey> Held(Dictionary<TileKey, FakeSurface> latest) => [.. latest.Where(static entry => !entry.Value.IsDisposed).Select(static entry => entry.Key)];

    /// <summary>Checks the cache's counts against the surfaces it holds, its disposals, and its budget.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="latest">The latest surface added for each key.</param>
    /// <param name="every">Every surface added.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Consistent(TileCache cache, Dictionary<TileKey, FakeSurface> latest, List<FakeSurface> every)
    {
        KeyValuePair<TileKey, FakeSurface>[] held = [.. latest.Where(static entry => !entry.Value.IsDisposed)];
        var bytes = held.Sum(static entry => entry.Value.ByteSize);
        var previewBytes = held.Where(static entry => entry.Key.IsPreview).Sum(static entry => entry.Value.ByteSize);
        var replaced = every.Except(latest.Values);
        return cache.Count == held.Length
            && cache.CurrentBytes == bytes
            && cache.PreviewBytes == previewBytes
            && cache.CurrentBytes <= cache.BudgetBytes
            && cache.PreviewBytes <= cache.BudgetBytes / PreviewShare
            && Array.TrueForAll(held, entry => cache.Contains(entry.Key))
            && every.TrueForAll(static surface => surface.Disposals <= 1)
            && replaced.All(static surface => surface.IsDisposed);
    }

    /// <summary>Checks that a window of tiles is covered exactly when every tile in it is held.</summary>
    /// <param name="cache">The cache.</param>
    /// <param name="page">A key of the page and scale to check.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool CoversMatchesContains(TileCache cache, TileKey page)
    {
        var window = new TileWindow(0, Math.Max(0, (int)page.Column), 0, page.Row);
        var all = true;
        for (var row = window.FirstRow; row <= window.LastRow; row++)
        {
            for (var column = window.FirstColumn; column <= window.LastColumn; column++)
            {
                all &= cache.Contains(page with { Column = (short)column, Row = (short)row });
            }
        }

        return cache.Covers(page, window) == all;
    }

    /// <summary>One step of a run.</summary>
    /// <param name="Kind">What it does.</param>
    /// <param name="Key">The key it adds, looks up, or names the document and page of.</param>
    /// <param name="Other">The second document of a removal under either of two.</param>
    /// <param name="Size">The size of the tile it adds, or the budget it sets.</param>
    private readonly record struct Step(StepKind Kind, TileKey Key, int Other, int Size);
}
