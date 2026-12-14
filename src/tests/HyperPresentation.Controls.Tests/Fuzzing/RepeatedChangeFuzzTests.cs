// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Rendering.Cpu;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Makes the same change again and changes controls that do not take changes.</summary>
public sealed class RepeatedChangeFuzzTests
{
    /// <summary>The most changes in one run.</summary>
    private const int MostChanges = 12;

    /// <summary>The number of places, scores and columns picked from, small so that they repeat.</summary>
    private const int Few = 3;

    /// <summary>The side of a tile.</summary>
    private const int Side = 4;

    /// <summary>The tiles a cache has room for.</summary>
    private const int Room = 2;

    /// <summary>The largest scale key.</summary>
    private const int MostScaleKey = 100_000;

    /// <summary>The side of a window.</summary>
    private const int WindowSide = 300;

    /// <summary>Verifies a tile added again under its key replaces the one before, and the newest is the one kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTilesAddedAgain_ReplaceTheOldOnes()
    {
        var checkedCases = 0;
        Gen.Int[0, Few - 1].Array[1, MostChanges].Sample(
            columns =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var surfaces = new CpuSurfaceFactory();
                using var cache = new TileCache(Room * Side * Side * sizeof(uint));
                foreach (var column in (int[])[columns[0], .. columns])
                {
                    var key = new TileKey(1, 0, 1, 0, (short)column, 0);
                    var surface = surfaces.Create(Side, Side);
                    cache.Add(key, surface);
                    if (!cache.TryGet(key, out var kept) || !ReferenceEquals(kept, surface))
                    {
                        return false;
                    }
                }

                return cache.Count <= Room;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a mask set again is kept, and a scale key gives back the scale it was made from.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMaskAndScaleKey_KeepWhatTheyWereGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[0, Few - 1].Array[1, MostChanges], Gen.Int[1, MostScaleKey]).Sample(
            (masks, key) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var field = new TextField();
                var radio = new RadioButton();
                foreach (var mask in (int[])[masks[0], .. masks])
                {
                    field.Mask = new('0', mask);
                    radio.Text = field.Mask;
                    if (field.Mask.Length != mask || radio.Text != field.Mask)
                    {
                        return false;
                    }
                }

                return TileGrid.ToScaleKey(TileGrid.FromScaleKey(key)) == key;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a meter keeps any value within its range, and a tree chooses only rows it has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValueAndRow_AreKeptInRange()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Gen.Double[-Few, Few], Gen.Const(double.NaN), Gen.Const(double.PositiveInfinity)), Gen.Int[-Few, Few]).Sample(
            (value, row) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var meter = new Meter { Maximum = 1, Value = value };
                var tree = new TreeView { Roots = [new("Root")] };
                tree.ChooseRow(row);
                return meter.Value is >= 0 and <= 1 && tree.SelectedNode is not null == (row == 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a grid lays its shown children out below each other, row by row, passing over hidden ones.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHiddenGridChildren_ArePassedOver()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, Few], Gen.Bool.Array[1, MostChanges]).Sample(
            (columns, shown) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var grid = new Grid { Columns = columns };
                var cells = shown.Select(static visible => new Button { Text = "A", IsVisible = visible }).ToArray();
                foreach (var cell in cells)
                {
                    grid.Add(cell);
                }

                using var driver = new ElementDriver(grid);
                var placed = cells.Where(static cell => cell.IsVisible).ToArray();
                return placed.Select((cell, index) => index < columns || cell.Bounds.Y > placed[index - columns].Bounds.Y).All(static below => below);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a window closes when asked whichever clicks its handlers failed on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFailingClicks_LeaveTheWindowClosable()
    {
        var checkedCases = 0;
        Gen.Bool.Array[1, MostChanges].Sample(
            failing =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var window = new FakeWindow(WindowSide, WindowSide);
                var column = new Column();
                var button = new Button { Text = "Break" };
                column.Add(button);
                var clicks = 0;
                using var handler = button.Clicked.Subscribe(_ =>
                {
                    var click = clicks;
                    clicks++;
                    if (failing[click])
                    {
                        throw new InvalidOperationException("The view model failed.");
                    }
                });
                using var ui = UiWindow.Attach(window, column, new("Form", 0, 0) { Logger = new RecordingLogger() });
                ui.Draw();
                var x = (int)ElementDriver.MiddleX(button);
                var y = (int)ElementDriver.MiddleY(button);
                for (var i = 0; i < failing.Length; i++)
                {
                    window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
                    window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
                }

                window.Close();

                return !ui.IsOpen && clicks == failing.Length;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a bar, a score and a shown area change only when they may and only to something new.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRepeatedChange_IsTakenOnlyWhenAllowedAndNew()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Int[0, Few - 1].Array[1, MostChanges]).Sample(
            (enabled, readOnly, values) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var bar = new ScrollBar { Maximum = Few, ViewportSize = 1, IsEnabled = enabled };
                var rating = new Rating { IsEnabled = enabled, IsReadOnly = readOnly };
                var view = new SheetView();
                foreach (var value in (int[])[values[0], .. values])
                {
                    var (before, score) = (bar.Value, rating.Value);
                    bar.Change(value);
                    rating.Choose(value);
                    view.ShownArea = new(value, 0, 0, value, value);
                    var expected = enabled && !readOnly ? Chosen(score, value) : score;
                    var moved = enabled ? Math.Min(value, Few - 1) : before;
                    if (Math.Abs(bar.Value - moved) > 0 || rating.Value != expected || view.ShownArea.Sheet != value)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Works out the score after choosing one, where choosing the current score clears it.</summary>
    /// <param name="current">The score before.</param>
    /// <param name="chosen">The score chosen.</param>
    /// <returns>The score after.</returns>
    private static int Chosen(int current, int chosen) => chosen == current && chosen > 0 ? 0 : chosen;
}
