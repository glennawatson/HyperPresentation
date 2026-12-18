// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks tiles by code, pointer and keyboard, and replaces the tiles, comparing the view with a plain set of checks.</summary>
public sealed class TileCheckFuzzTests
{
    /// <summary>The most steps of a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The most tiles a replacement makes.</summary>
    private const int MostTiles = 16;

    /// <summary>The kinds of step.</summary>
    private const int Kinds = 6;

    /// <summary>Verifies that after any steps the checks are the ones a set of tile numbers holds, and the signals report each change the user makes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheChecksOfAModel()
    {
        var cases = 0;
        var step = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[-1, MostTiles], Gen.Int[-1, MostTiles], static (kind, first, second) => new Step(kind, first, second));
        step.Array[1, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                return Holds(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that pointer and key use of a window with checkable tiles never leaves a check or the current tile outside the tiles.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyUse_KeepsChecksAndCurrentTileInsideTheTiles()
    {
        var cases = 0;
        var keys = Gen.OneOf(Key.Space, Key.Left, Key.Right, Key.Up, Key.Down, Key.Home, Key.End, Key.Enter);
        var held = Gen.OneOf(KeyModifiers.None, KeyModifiers.Shift);
        var use = Gen.Select(Gen.Int[0, Kinds - 1], Gen.Int[0, CheckableTiles.Count + 1], keys, held, static (kind, tile, key, modifiers) => new Use(kind, tile, key, modifiers));
        use.Array[1, MostSteps].Sample(
            uses =>
            {
                _ = Interlocked.Increment(ref cases);
                using var tiles = new CheckableTiles();
                foreach (var next in uses)
                {
                    Drive(tiles, next);
                    var checks = tiles.View.CheckedIndices;
                    var count = tiles.View.Tiles.Count;
                    if (checks.Any(check => check < 0 || check >= count) || tiles.View.SelectedIndex >= count)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Runs the steps against a view and a model.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns>Whether the view matched the model after every step.</returns>
    private static bool Holds(Step[] steps)
    {
        var heard = new List<int[]>();
        var model = new SortedSet<int>();
        var count = MostTiles;
        using var view = new TileView { Tiles = CheckableTiles.Make(count, 0), IsMultiSelect = true };
        using var watch = view.CheckedIndicesChanged.SubscribeSafe(checks => heard.Add([.. checks]));
        foreach (var step in steps)
        {
            var before = heard.Count;
            var changed = Apply(view, model, ref count, step);
            int[] expected = [.. model];
            if (!view.CheckedIndices.SequenceEqual(expected) || (changed ? heard.Count == before || !heard[^1].SequenceEqual(expected) : heard.Count != before))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Does one step to the view and the model.</summary>
    /// <param name="view">The view.</param>
    /// <param name="model">The checked tiles.</param>
    /// <param name="count">The tiles there are now.</param>
    /// <param name="step">The step.</param>
    /// <returns>Whether the checks changed by the user's doing, so the view had to signal.</returns>
    private static bool Apply(TileView view, SortedSet<int> model, ref int count, Step step)
    {
        var inside = step.First >= 0 && step.First < count;
        switch (step.Kind)
        {
            case 0:
            {
                view.Toggle(step.First);
                return inside && (model.Remove(step.First) || model.Add(step.First));
            }

            case 1:
            {
                view.CheckRange(step.First, step.Second);
                var both = inside && step.Second >= 0 && step.Second < count;
                var added = false;
                for (var tile = Math.Min(step.First, step.Second); both && tile <= Math.Max(step.First, step.Second); tile++)
                {
                    added |= model.Add(tile);
                }

                return added;
            }

            case 1 + 1:
            {
                // The same length keeps every check, as when a picture arrives.
                view.Tiles = CheckableTiles.Make(count, Math.Max(0, step.Second));
                return false;
            }

            case 1 + 1 + 1:
            {
                var shown = Math.Max(0, step.First);
                count = shown;
                view.Tiles = CheckableTiles.Make(shown, 0);
                _ = model.RemoveWhere(tile => tile >= shown);
                return false;
            }

            case 1 + 1 + 1 + 1:
            {
                view.CheckedIndices = [step.First, step.Second];
                model.Clear();
                AddInside(model, step.First, count);
                AddInside(model, step.Second, count);
                return false;
            }

            default:
            {
                view.ToggleCurrent();
                return false;
            }
        }
    }

    /// <summary>Adds a tile to the model when it is there.</summary>
    /// <param name="model">The checked tiles.</param>
    /// <param name="tile">The tile.</param>
    /// <param name="count">The tiles there are.</param>
    private static void AddInside(SortedSet<int> model, int tile, int count)
    {
        if (tile >= 0 && tile < count)
        {
            _ = model.Add(tile);
        }
    }

    /// <summary>Does one use of the window.</summary>
    /// <param name="tiles">The window.</param>
    /// <param name="use">The use.</param>
    private static void Drive(CheckableTiles tiles, Use use)
    {
        switch (use.Kind)
        {
            case 0:
            {
                tiles.ClickBox(use.Tile % CheckableTiles.Count, use.Held);
                break;
            }

            case 1:
            {
                tiles.ClickBody(use.Tile % CheckableTiles.Count, use.Held);
                break;
            }

            case 1 + 1:
            {
                tiles.View.Tiles = CheckableTiles.Make(CheckableTiles.Count, use.Tile);
                tiles.Driver.Paint();
                break;
            }

            case 1 + 1 + 1:
            {
                tiles.View.Tiles = CheckableTiles.Make(use.Tile, 0);
                tiles.Driver.Paint();
                break;
            }

            default:
            {
                _ = tiles.Press(use.Key, use.Held);
                break;
            }
        }
    }

    /// <summary>One step of a case.</summary>
    /// <param name="Kind">What the step does.</param>
    /// <param name="First">A tile.</param>
    /// <param name="Second">Another tile.</param>
    private sealed record Step(int Kind, int First, int Second);

    /// <summary>One use of the window.</summary>
    /// <param name="Kind">What the use does.</param>
    /// <param name="Tile">A tile, or a number of tiles.</param>
    /// <param name="Key">The key.</param>
    /// <param name="Held">The modifiers held.</param>
    private sealed record Use(int Kind, int Tile, Key Key, KeyModifiers Held);
}
