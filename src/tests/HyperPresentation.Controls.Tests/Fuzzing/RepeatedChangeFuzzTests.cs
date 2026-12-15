// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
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

    /// <summary>Verifies a tag signals its removal only while it is enabled and removable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTag_IsRemovedOnlyWhenItMayBe()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Bool).Sample(
            (enabled, removable) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var tag = new Tag { Text = "Tag", IsEnabled = enabled, IsRemovable = removable };
                var removed = 0;
                using var subscription = tag.Removed.Subscribe(_ => removed++);
                tag.Remove();
                return removed == (enabled && removable ? 1 : 0);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a working progress bar draws at any moment, enabled or not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWorkingBar_DrawsAtAnyMoment()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Bool, Gen.Int[0, MostScaleKey]).Sample(
            (still, moment) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var frame = new CpuFrame(WindowSide, WindowSide);
                var look = TestLook.For(frame.Shapes) with { ReduceMotion = still };
                using (var pass = frame.Backend.BeginFrame())
                {
                    var bounds = new LayoutRect(0, 0, WindowSide, WindowSide);
                    ProgressPainter.DrawRunning(pass, look, bounds, moment, ControlState.None);
                    ProgressPainter.DrawRunning(pass, look, bounds, moment, ControlState.Disabled);
                }

                // Held still, the segment sits in the middle, so there is always something to see.
                return !still || frame.Backend.FramePixels.ContainsAnyExcept((byte)0);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies kept number texts hold at least one and at most as many as asked, and read as the number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumberTexts_KeepWithinTheirBounds()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int, Gen.Int.Array[1, MostChanges]).Sample(
            (capacity, numbers) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var texts = new NumberTexts(capacity);
                return texts.Capacity >= 1
                    && texts.Capacity <= Math.Max(1, capacity)
                    && Array.TrueForAll(numbers, number => texts.Of(number) == number.ToString(CultureInfo.CurrentCulture) && texts.Of(number) == number.ToString(CultureInfo.CurrentCulture));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies pasting puts the text in a field on one line, and pasting nothing changes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyPastedText_IsKeptOnOneLine()
    {
        var checkedCases = 0;
        var pasted = Gen.OneOf(Gen.Const((string)null!), Gen.Const(string.Empty), Gen.String[Gen.Char["a\r\n "], 1, MostChanges]);
        pasted.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var field = new TextField { Text = "x" };
                ElementTextInput.Paste(field, text);
                return !field.Text.Contains('\n', StringComparison.Ordinal) && (!string.IsNullOrEmpty(text) || field.Text == "x");
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a meter keeps any value within its range and takes any name, and a tree chooses only rows it has.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValueAndRow_AreKeptInRange()
    {
        var checkedCases = 0;
        var values = Gen.OneOf(Gen.Double[-Few, Few], Gen.Const(double.NaN), Gen.Const(double.PositiveInfinity));
        Gen.Select(values, Gen.Int[-Few, Few], Gen.OneOf(Gen.Const((string)null!), Gen.Const("Storage used"))).Sample(
            (value, row, name) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var meter = new Meter { Maximum = 1, Value = value, Text = name };
                var tree = new TreeView { Roots = [new("Root")] };
                tree.ChooseRow(row);
                return meter.Value is >= 0 and <= 1 && meter.Text == (name ?? string.Empty) && tree.SelectedNode is not null == (row == 0);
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
        Gen.Select(Gen.Bool.Array[1, MostChanges], Gen.Bool).Sample(
            (failing, shortOfMemory) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var logger = new RecordingLogger();
                var fails = Array.Exists(failing, static fail => fail);
                try
                {
                    var (window, ui, clicks) = ClickFailingButton(failing, shortOfMemory, logger);
                    using (window)
                    using (ui)
                    {
                        window.Close();
                        return !ui.IsOpen && clicks[0] == failing.Length && fails == (logger.Entries.Length > 0) && !(shortOfMemory && fails);
                    }
                }
                catch (MemoryShortageException)
                {
                    // Running out of memory is not carried on from, so it reaches whoever raised the event.
                    return shortOfMemory && fails;
                }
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

    /// <summary>Clicks a button whose handler fails on the chosen clicks.</summary>
    /// <param name="failing">Which clicks fail.</param>
    /// <param name="shortOfMemory">Whether they fail for lack of memory.</param>
    /// <param name="logger">The logger the window reports to.</param>
    /// <returns>The window, its running tree and the number of clicks the handler saw.</returns>
    /// <exception cref="MemoryShortageException">Thrown from the handler, and escaping the clicks, when short of memory.</exception>
    private static Clicked ClickFailingButton(bool[] failing, bool shortOfMemory, RecordingLogger logger)
    {
        var window = new FakeWindow(WindowSide, WindowSide);
        var column = new Column();
        var button = new Button { Text = "Break" };
        column.Add(button);
        var clicks = new int[1];
        var handler = button.Clicked.Subscribe(_ =>
        {
            var click = clicks[0];
            clicks[0]++;
            if (failing[click])
            {
                throw shortOfMemory ? new MemoryShortageException() : new InvalidOperationException("The view model failed.");
            }
        });
        var ui = UiWindow.Attach(window, column, new("Form", 0, 0) { Logger = logger });
        ui.Draw();
        var x = (int)ElementDriver.MiddleX(button);
        var y = (int)ElementDriver.MiddleY(button);
        for (var i = 0; i < failing.Length; i++)
        {
            window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
            window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
        }

        GC.KeepAlive(handler);
        return new(window, ui, clicks);
    }

    /// <summary>Works out the score after choosing one, where choosing the current score clears it.</summary>
    /// <param name="current">The score before.</param>
    /// <param name="chosen">The score chosen.</param>
    /// <returns>The score after.</returns>
    private static int Chosen(int current, int chosen) => chosen == current && chosen > 0 ? 0 : chosen;

    /// <summary>A window clicked on.</summary>
    /// <param name="Window">The window.</param>
    /// <param name="Ui">The running tree.</param>
    /// <param name="Clicks">The clicks the handler saw, in one place.</param>
    private sealed record Clicked(FakeWindow Window, UiWindow Ui, int[] Clicks);
}
