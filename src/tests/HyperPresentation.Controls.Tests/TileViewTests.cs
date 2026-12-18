// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the tile view's state: its tiles, selection, signals, row mapping and disposal.</summary>
public sealed class TileViewTests
{
    /// <summary>The tiles of most tests.</summary>
    private const int Tiles = 7;

    /// <summary>The columns of the test grid.</summary>
    private const int Columns = 3;

    /// <summary>A tile in the second row.</summary>
    private const int InSecondRow = 4;

    /// <summary>A shorter list.</summary>
    private const int Shorter = 2;

    /// <summary>The rows the test grid makes of seven tiles in three columns.</summary>
    private const int Rows = 3;

    /// <summary>The rows a new view shows.</summary>
    private const int DefaultRows = 3;

    /// <summary>The side the size is raised to.</summary>
    private const int ZeroSize = 0;

    /// <summary>Verifies the defaults of a new view.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NewView_HasNoTilesAndNothingSelected()
    {
        using var view = new TileView();

        await Assert.That(view.Tiles.Count).IsEqualTo(0);
        await Assert.That(view.SelectedIndex).IsEqualTo(-1);
        await Assert.That(view.VisibleRows).IsEqualTo(DefaultRows);
        await Assert.That(view.TileSize).IsGreaterThan(0);
        await Assert.That(view.HoverTile).IsEqualTo(-1);
    }

    /// <summary>Verifies that no tiles at all becomes an empty list, a size is at least a pixel, and the selection is kept inside a shorter list.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Setters_KeepTheViewConsistent()
    {
        using var view = new TileView { Tiles = Make(Tiles), SelectedIndex = Tiles - 1 };

        view.Tiles = Make(Shorter);
        var shortened = view.SelectedIndex;
        view.Tiles = null!;
        view.TileSize = AtRunTime.Value(ZeroSize);
        view.SelectedIndex = Tiles;

        await Assert.That(shortened).IsEqualTo(Shorter - 1);
        await Assert.That(view.Tiles.Count).IsEqualTo(0);
        await Assert.That(view.TileSize).IsEqualTo(1);
        await Assert.That(view.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that the selection is clamped to the tiles there are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectedIndex_IsClampedToTheTiles()
    {
        using var view = new TileView { Tiles = Make(Tiles) };

        view.SelectedIndex = Tiles + Tiles;
        var high = view.SelectedIndex;
        view.SelectedIndex = AtRunTime.Value(-Tiles);

        await Assert.That(high).IsEqualTo(Tiles - 1);
        await Assert.That(view.SelectedIndex).IsEqualTo(-1);
    }

    /// <summary>Verifies that the rows are the tiles over the columns, and the current row follows the selection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rows_FollowTheColumns()
    {
        using var view = new TileView { Tiles = Make(Tiles), Columns = Columns };
        var none = view.CurrentRow;

        view.SelectedIndex = InSecondRow;

        await Assert.That(view.RowCount).IsEqualTo(Rows);
        await Assert.That(none).IsEqualTo(-1);
        await Assert.That(view.CurrentRow).IsEqualTo(1);
    }

    /// <summary>Verifies that choosing selects and signals once, and ignores a disabled view, a bad index and the tile already chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SelectsAndSignals()
    {
        using var view = new TileView { Tiles = Make(Tiles) };
        var chosen = new List<int>();
        using var watch = view.SelectedIndexChanged.SubscribeSafe(chosen.Add);

        view.Choose(1);
        view.Choose(1);
        view.Choose(-1);
        view.Choose(Tiles);
        view.IsEnabled = false;
        view.Choose(Shorter);

        await Assert.That(chosen).IsEquivalentTo([1]);
        await Assert.That(view.SelectedIndex).IsEqualTo(1);
    }

    /// <summary>Verifies that activating signals the selected tile, and does nothing when disabled or when nothing is selected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_SignalsTheSelectedTile()
    {
        using var view = new TileView { Tiles = Make(Tiles) };
        var activated = new List<int>();
        using var watch = view.Activated.SubscribeSafe(activated.Add);

        view.Activate();
        view.SelectedIndex = Shorter;
        view.Activate();
        view.ActivateRow();
        view.IsEnabled = false;
        view.Activate();

        await Assert.That(activated).IsEquivalentTo([Shorter, Shorter]);
    }

    /// <summary>Verifies that choosing a row keeps the column, stops at the last tile, and starts at the first column when nothing was chosen.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChooseRow_KeepsTheColumn()
    {
        using var view = new TileView { Tiles = Make(Tiles), Columns = Columns };

        view.ChooseRow(1);
        var fromNothing = view.SelectedIndex;
        view.ChooseRow(1);
        view.ChooseRow(Rows - 1);
        var clamped = view.SelectedIndex;

        await Assert.That(fromNothing).IsEqualTo(Columns);
        await Assert.That(clamped).IsEqualTo(Tiles - 1);
    }

    /// <summary>Verifies that disposing releases the surfaces the view holds and empties them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_ReleasesItsSurfaces()
    {
        var view = new TileView { Tiles = Make(Tiles) };
        var surface = new FakeSurface(1);
        view.Surfaces[view.Tiles[0].Image!] = surface;

        view.Dispose();

        await Assert.That(surface.IsDisposed).IsTrue();
        await Assert.That(view.Surfaces.Count).IsEqualTo(0);
    }

    /// <summary>Makes the tiles of a test grid, each holding a blank picture one pixel across.</summary>
    /// <param name="count">The number of tiles to make.</param>
    /// <returns>The tiles made.</returns>
    private static Tile[] Make(int count)
    {
        var tiles = new Tile[count];
        for (var i = 0; i < count; i++)
        {
            tiles[i] = new($"Tile {i}", new(1, 1, new byte[sizeof(uint)]));
        }

        return tiles;
    }
}
