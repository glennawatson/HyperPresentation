// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tile view keeps its current tile and its checked tiles inside its tiles, and signals what the user chooses and checks.</summary>
public sealed class TileViewMemberTests
{
    /// <summary>The most tiles the fuzz test makes.</summary>
    private const int MostTiles = 8;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The place of the second tile.</summary>
    private const int SecondTile = 1;

    /// <summary>The place of the third tile.</summary>
    private const int ThirdTile = 2;

    /// <summary>The number of tiles in the example tests.</summary>
    private const int ExampleTiles = 4;

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the tiles.</summary>
        SetTiles = 0,

        /// <summary>Sets the current tile from code.</summary>
        SetSelected = 1,

        /// <summary>Chooses a tile as the user would.</summary>
        Choose = 2,

        /// <summary>Turns a tile's check over.</summary>
        Toggle = 3,

        /// <summary>Checks a range of tiles.</summary>
        CheckRange = 4,

        /// <summary>Sets the checked tiles from code.</summary>
        SetChecked = 5,
    }

    /// <summary>Verifies that a new tile view has no tiles, no current tile, and nothing checked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTilesAndNothingChecked()
    {
        using var view = new TileView();

        using (Assert.Multiple())
        {
            await Assert.That(view.Tiles.Count).IsEqualTo(0);
            await Assert.That(view.SelectedIndex).IsEqualTo(-1);
            await Assert.That(view.CheckedIndices.Count).IsEqualTo(0);
            await Assert.That(view.CheckAnchor).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that a tile size under 1 is held at 1.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TileSize_IsAtLeastOne()
    {
        using var view = new TileView { TileSize = AtRunTime.Value(int.MinValue) };

        await Assert.That(view.TileSize).IsEqualTo(1);
    }

    /// <summary>Verifies that choosing a tile signals once, and choosing it again or a tile that is not there signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsEachNewTileOnce()
    {
        using var view = new TileView { Tiles = Tiles(ExampleTiles) };
        var seen = new List<int>();
        using var watch = view.SelectedIndexChanged.SubscribeSafe(seen.Add);

        view.Choose(ThirdTile);
        view.Choose(ThirdTile);
        view.Choose(ExampleTiles);
        view.Choose(-1);

        await Assert.That(seen).IsEquivalentTo([ThirdTile]);
    }

    /// <summary>Verifies that turning a check over checks the tile and then clears it, signalling the checked tiles each time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Toggle_ChecksAndThenClearsTheTile()
    {
        using var view = new TileView { Tiles = Tiles(ExampleTiles), IsMultiSelect = true };
        var seen = new List<int[]>();
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(checkedTiles => seen.Add([.. checkedTiles]));

        view.Toggle(ThirdTile);
        view.Toggle(SecondTile);
        view.Toggle(ThirdTile);

        using (Assert.Multiple())
        {
            await Assert.That(seen.Count).IsEqualTo(ThirdTile + 1);
            await Assert.That(seen[0]).IsEquivalentTo([ThirdTile]);
            await Assert.That(seen[1]).IsEquivalentTo([SecondTile, ThirdTile]);
            await Assert.That(seen[ThirdTile]).IsEquivalentTo([SecondTile]);
        }
    }

    /// <summary>Verifies that a range of checks runs in either direction and sets the anchor to where it started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CheckRange_RunsInEitherDirection()
    {
        using var view = new TileView { Tiles = Tiles(ExampleTiles), IsMultiSelect = true };

        view.CheckRange(ThirdTile, SecondTile);

        using (Assert.Multiple())
        {
            await Assert.That(view.CheckedIndices).IsEquivalentTo([SecondTile, ThirdTile]);
            await Assert.That(view.CheckAnchor).IsEqualTo(ThirdTile);
        }
    }

    /// <summary>Verifies that fewer tiles drop the checks past their end and pull the current tile back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_Shortened_DropChecksAndPullTheCurrentTileBack()
    {
        using var view = new TileView { Tiles = Tiles(ExampleTiles), IsMultiSelect = true };
        view.Choose(ExampleTiles - 1);
        view.Toggle(ExampleTiles - 1);
        view.Toggle(0);

        view.Tiles = Tiles(SecondTile + 1);

        using (Assert.Multiple())
        {
            await Assert.That(view.SelectedIndex).IsEqualTo(SecondTile);
            await Assert.That(view.CheckedIndices).IsEquivalentTo([0]);
        }
    }

    /// <summary>Verifies that after any tiles, choices and checks, the current tile and every checked tile are inside the tiles and the checks stay in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheCurrentAndCheckedTilesInsideTheTiles()
    {
        var step = Gen.Select(Gen.Enum<Target>(), Gen.Int[0, MostTiles], PropertyValues.Int, PropertyValues.Int, static (which, count, first, second) => new Step(which, count, first, second));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var view = new TileView { IsMultiSelect = true };
                foreach (var step in steps)
                {
                    Apply(view, step);
                    var checks = view.CheckedIndices;
                    var inside = checks.All(tile => tile >= 0 && tile < view.Tiles.Count);
                    var ordered = checks.Zip(checks.Skip(1)).All(static pair => pair.First < pair.Second);
                    if (view.SelectedIndex < -1 || view.SelectedIndex >= Math.Max(view.Tiles.Count, 1) || !inside || !ordered)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the current tile and the checked tiles inside the tiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCurrentAndCheckedTilesInsideTheTiles() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new TileView { Tiles = Tiles(ExampleTiles), IsMultiSelect = true },
            static view => view.SelectedIndex >= -1 && view.SelectedIndex < view.Tiles.Count && view.CheckedIndices.All(tile => tile >= 0 && tile < view.Tiles.Count))).IsTrue();

    /// <summary>Makes tiles with captions and no pictures.</summary>
    /// <param name="count">The number of tiles.</param>
    /// <returns>The tiles.</returns>
    private static Tile[] Tiles(int count) => [.. Enumerable.Range(0, count).Select(static place => new Tile($"Picture {place}", null))];

    /// <summary>Does one step to a tile view.</summary>
    /// <param name="view">The view.</param>
    /// <param name="step">The step.</param>
    private static void Apply(TileView view, Step step)
    {
        switch (step.Which)
        {
            case Target.SetTiles:
            {
                view.Tiles = Tiles(step.Count);
                break;
            }

            case Target.SetSelected:
            {
                view.SelectedIndex = step.First;
                break;
            }

            case Target.Choose:
            {
                view.Choose(step.First);
                break;
            }

            case Target.Toggle:
            {
                view.Toggle(step.First);
                break;
            }

            case Target.CheckRange:
            {
                view.CheckRange(step.First, step.Second);
                break;
            }

            default:
            {
                view.CheckedIndices = [step.First, step.Second];
                break;
            }
        }
    }

    /// <summary>One step: what it does, and the number of tiles or the tiles it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Count">The number of tiles to set.</param>
    /// <param name="First">The first tile to use.</param>
    /// <param name="Second">The second tile to use.</param>
    private sealed record Step(Target Which, int Count, int First, int Second);
}
