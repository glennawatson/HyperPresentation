// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Fuzzes the hosting and sheet values: dialog answers, backend resources, file dialog entries, rendered tiles and the numbered enums.</summary>
public sealed class HostingValuesFuzzTests
{
    /// <summary>The most times a case answers a dialog.</summary>
    private const int MostAnswers = 12;

    /// <summary>The number of tasks that answer one dialog at once.</summary>
    private const int Racers = 32;

    /// <summary>The side of the frame the resources are made for.</summary>
    private const int FrameSide = 8;

    /// <summary>Verifies that a dialog is answered by the first try only, however many follow, and that taking it down always works.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryAnswer_AnyNumberOfTries_SucceedsOnlyOnce()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostAnswers], Gen.Bool).Sample(
            (tries, takeDown) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var answer = new DialogAnswer(new());
                var wins = 0;
                for (var i = 0; i < tries; i++)
                {
                    wins += answer.TryAnswer() ? 1 : 0;
                }

                if (takeDown)
                {
                    answer.TakeDown();
                }

                return wins == 1 && !answer.TryAnswer();
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that of many tasks answering one dialog at once, exactly one is told it answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task TryAnswer_ManyTasksAtOnce_TellsExactlyOne()
    {
        var answer = new DialogAnswer(new());
        var results = await Task.WhenAll(Enumerable.Range(0, Racers).Select(_ => Task.Run(answer.TryAnswer)));

        await Assert.That(results.Count(static won => won)).IsEqualTo(1);
    }

    /// <summary>Verifies that resources made for a backend hold the backend and its shared parts, and let go of them without failing, twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task BackendResources_AnyFrame_HoldTheBackendAndDisposeTwice()
    {
        var checkedCases = 0;
        Gen.Int[1, FrameSide].Sample(
            side =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(side, side);
                var resources = BackendResources.Create(frame.Backend);
                var holds = resources.Backend == frame.Backend && resources.Shapes is not null && resources.Text is not null;
                resources.Dispose();
                resources.Dispose();
                return holds;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies that a file dialog entry and a rendered tile read back what they were given and compare by value.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task EntryAndTile_AnyParts_ReadBackAndCompareByValue()
    {
        using var scope = new FrameScope();
        var surface = scope.Surface(1, 1);
        var checkedCases = 0;
        Gen.Select(Gen.String, Gen.String, Gen.Bool, FuzzValues.Int, FuzzValues.Int).Sample(
            (label, path, isDirectory, number, other) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var entry = new FileDialogEntry(label, path, isDirectory);
                var key = new TileKey(number, other, number, other, (short)number, (short)other);
                var tile = new RenderedTile(key, surface);
                return entry.Label == label && entry.FullPath == path && entry.IsDirectory == isDirectory
                    && entry == new FileDialogEntry(label, path, isDirectory) && entry != entry with { IsDirectory = !isDirectory }
                    && tile.Key == key && tile.Surface == surface && tile == new RenderedTile(key, surface);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that the scheme groups and sheet drags are numbered from nothing without a gap, and that every number gives a distinct name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Enums_EveryValue_IsNumberedWithoutAGap()
    {
        int[] groups = [.. Enum.GetValues<SchemeGroup>().Select(static group => (int)group).Order()];
        int[] drags = [.. Enum.GetValues<SheetDrag>().Select(static drag => (int)drag).Order()];

        await Assert.That(groups).IsEquivalentTo(Enumerable.Range(0, groups.Length));
        await Assert.That(drags).IsEquivalentTo(Enumerable.Range(0, drags.Length));
    }
}
