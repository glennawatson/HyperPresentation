// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks checklists, vertical and ticked sliders, scrolling across, and tile views.</summary>
public sealed class CollectionsTests
{
    /// <summary>The viewport's width.</summary>
    private const int Width = 640;

    /// <summary>The viewport's height.</summary>
    private const int Height = 400;

    /// <summary>The tiles in a long tile view.</summary>
    private const int ManyTiles = 200;

    /// <summary>The side of a tile's picture.</summary>
    private const int Side = 48;

    /// <summary>The middle of the third row, in rows.</summary>
    private const double ThirdRow = 2.5;

    /// <summary>A slider's range.</summary>
    private const int Ten = 10;

    /// <summary>A wide button's width, wider than the viewport.</summary>
    private const int Wide = 1500;

    /// <summary>Verifies that a multi-select list checks rows by click and Space, and signals the checked rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Checklist_ChecksByClickAndSpace()
    {
        using var window = new FakeWindow(Width, Height);
        var list = new ListView { Items = ["Colours", "Spacing", "Sounds"], IsMultiSelect = true };
        using var ui = Open(window, list);
        var changes = new List<IReadOnlyList<int>>();
        using var watch = list.CheckedChanged.SubscribeSafe(changes.Add);
        var row = ui.Host.Look.Metrics.RowHeight;
        var area = ListPainter.RowArea(ui.Host.Look, list.Bounds);

        Click(window, (int)(area.X + row), (int)(area.Y + (row * ThirdRow)));
        Press(window, Key.Up);
        Press(window, Key.Space);

        await Assert.That(list.CheckedIndices).IsEquivalentTo([1, 1 + 1]);
        await Assert.That(changes.Count).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies that a vertical slider puts the least at the bottom and follows a drag up, and counts its ticks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VerticalSlider_RunsUp()
    {
        using var window = new FakeWindow(Width, Height);
        var slider = new Slider { IsVertical = true, Minimum = 0, Maximum = Ten, Step = 1, ShowTicks = true };
        using var ui = Open(window, slider);
        var bounds = slider.Bounds;

        Click(window, (int)(bounds.X + (bounds.Width * Painting.Ink.Half)), (int)(bounds.Y + 1));

        await Assert.That(bounds.Height).IsGreaterThan(bounds.Width);
        await Assert.That(slider.Value).IsEqualTo(slider.Maximum);
        await Assert.That(slider.Steps).IsEqualTo(Ten);
    }

    /// <summary>Verifies that a scrolled view wider than its box scrolls across with Shift and the wheel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScrollView_ScrollsAcross()
    {
        using var window = new FakeWindow(Width, Height);
        var scroll = new ScrollView { Grow = 1 };
        var button = new Button { Text = "Wide", Width = Wide };
        scroll.Add(button);
        using var ui = Open(window, scroll);
        var before = button.Bounds.X;

        window.Raise(new(WindowEventKind.PointerMoved, Width >> 1, Height >> 1, 0, 0));
        window.Raise(new(WindowEventKind.Scrolled, 0, -WindowEvent.ScrollNotch, 0, (uint)KeyModifiers.Shift));
        Draw(window);

        await Assert.That(scroll.ScrollAcross).IsGreaterThan(0);
        await Assert.That(button.Bounds.X).IsLessThan(before);
    }

    /// <summary>Verifies that a tile view fills its width with tiles, the arrows move across and down, and a click chooses.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_FillTheWidthAndMove()
    {
        using var window = new FakeWindow(Width, Height);
        var tiles = new TileView { Tiles = Make(ManyTiles), TileSize = Side, Grow = 1 };
        using var ui = Open(window, tiles);
        ui.Host.Focus(tiles);
        var look = ui.Host.Look;
        var columns = tiles.Columns;

        Press(window, Key.Down);
        Press(window, Key.Right);
        Press(window, Key.Down);
        var moved = tiles.SelectedIndex;
        var area = ElementRows.RowArea(look, tiles);
        Click(window, (int)(area.X + 1), (int)(area.Y + 1));

        await Assert.That(columns).IsEqualTo((int)(area.Width / ElementRows.CellWidth(look, tiles)));
        await Assert.That(moved).IsEqualTo(1 + columns);
        await Assert.That(tiles.SelectedIndex).IsEqualTo(0);
    }

    /// <summary>Verifies that a tile view keeps surfaces only for the pictures in view, and lets them go as it scrolls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tiles_KeepOnlyShownPictures()
    {
        using var window = new FakeWindow(Width, Height);
        var tiles = new TileView { Tiles = Make(ManyTiles), TileSize = Side, Grow = 1 };
        using var ui = Open(window, tiles);
        var shown = tiles.Surfaces.Count;
        var first = tiles.Tiles[0].Image!;
        ui.Host.Focus(tiles);

        Press(window, Key.End);
        Draw(window);

        await Assert.That(shown).IsGreaterThan(0);
        await Assert.That(shown).IsLessThan(ManyTiles);
        await Assert.That(tiles.Surfaces.ContainsKey(first)).IsFalse();
        await Assert.That(tiles.Surfaces.Count).IsLessThanOrEqualTo(shown + tiles.Columns);
    }

    /// <summary>Draws a checklist, a ticked slider and tiles in the soft light scheme.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsCollections(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        var list = new ListView { Items = ["Colours", "Spacing", "Sounds"], IsMultiSelect = true, VisibleRows = 1 + 1 + 1 };
        list.CheckedIndices = [0, 1 + 1];
        var row = new Row { Padding = Side >> 1 >> 1 };
        row.Add(list);
        row.Add(new Slider { IsVertical = true, Maximum = Ten, Step = 1, ShowTicks = true, Value = Ten >> 1 });
        var tiles = new TileView { Tiles = Make(Ten), TileSize = Side, SelectedIndex = 1, Grow = 1 };
        var column = new Column { Padding = Side >> 1 >> 1 };
        column.Add(row);
        column.Add(tiles);
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-collections.png", column, cancellationToken);

        await Assert.That(tiles.Columns).IsGreaterThan(1);
    }

    /// <summary>Makes tiles, each with a small picture of one calm colour.</summary>
    /// <param name="count">How many tiles to make.</param>
    /// <returns>The tiles, numbered from one.</returns>
    private static Tile[] Make(int count)
    {
        var tiles = new Tile[count];
        for (var i = 0; i < count; i++)
        {
            var color = ColorPicker.CalmColors[i % ColorPicker.CalmColors.Count];
            var pixels = new byte[Side * Side * sizeof(uint)];
            for (var at = 0; at < pixels.Length; at += sizeof(uint))
            {
                BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(at), color);
            }

            tiles[i] = new($"Page {i + 1}", new(Side, Side, pixels));
        }

        return tiles;
    }

    /// <summary>Opens a window on one element in a column.</summary>
    /// <param name="window">The window.</param>
    /// <param name="element">The element.</param>
    /// <returns>The running window.</returns>
    private static Hosting.UiWindow Open(FakeWindow window, Element element)
    {
        var column = new Column();
        column.Add(element);
        var ui = Hosting.UiWindow.Attach(window, column, new("Collections", 0, 0));
        Draw(window);
        return ui;
    }

    /// <summary>Asks the window to draw.</summary>
    /// <param name="window">The window.</param>
    private static void Draw(FakeWindow window) => window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

    /// <summary>Clicks a point.</summary>
    /// <param name="window">The window.</param>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    private static void Click(FakeWindow window, int x, int y)
    {
        window.Raise(new(WindowEventKind.PointerDown, x, y, (uint)PointerButtons.Left, 0));
        window.Raise(new(WindowEventKind.PointerUp, x, y, (uint)PointerButtons.Left, 0));
    }

    /// <summary>Presses a key.</summary>
    /// <param name="window">The window.</param>
    /// <param name="key">The key.</param>
    private static void Press(FakeWindow window, Key key) => window.Raise(new(WindowEventKind.KeyDown, 0, 0, (uint)key, 0));
}
