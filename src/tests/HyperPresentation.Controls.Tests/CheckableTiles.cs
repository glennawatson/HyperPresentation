// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Tests;

/// <summary>A tile view with check boxes in a small window, tall enough for two rows of its tiles, and helpers to click and press keys on it.</summary>
internal sealed class CheckableTiles : IDisposable
{
    /// <summary>The tiles of the view.</summary>
    internal const int Count = 12;

    /// <summary>The side of the window.</summary>
    private const int Width = 200;

    /// <summary>The height of the window.</summary>
    private const int Height = 200;

    /// <summary>The side of a picture.</summary>
    private const int Side = 40;

    /// <summary>The distance from a tile's edge to the point a click on its body lands on.</summary>
    private const double Edge = 3;

    /// <summary>One half.</summary>
    private const double Half = 0.5;

    /// <summary>Initializes a new instance of the <see cref="CheckableTiles"/> class with check boxes.</summary>
    internal CheckableTiles()
        : this(true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CheckableTiles"/> class.</summary>
    /// <param name="checkable">Whether tiles have check boxes.</param>
    internal CheckableTiles(bool checkable)
    {
        View = new() { Tiles = Make(Count, 0), TileSize = Side, IsMultiSelect = checkable, Grow = 1 };
        var column = new Column();
        column.Add(View);
        Driver = new(column, Width, Height);
        Driver.Host.Focus(View);
        Driver.Layout();
    }

    /// <summary>Gets the view.</summary>
    internal TileView View { get; }

    /// <summary>Gets the driver.</summary>
    internal ElementDriver Driver { get; }

    /// <inheritdoc/>
    public void Dispose() => Driver.Dispose();

    /// <summary>Makes tiles, the first few with a picture, as a lazily rendered list fills in.</summary>
    /// <param name="count">How many tiles to make.</param>
    /// <param name="pictures">How many of the first tiles have a picture.</param>
    /// <returns>The new tiles.</returns>
    internal static Tile[] Make(int count, int pictures)
    {
        var tiles = new Tile[count];
        for (var i = 0; i < count; i++)
        {
            tiles[i] = new($"Page {i + 1}", i < pictures ? new(Side, Side, new byte[Side * Side * sizeof(uint)]) : null);
        }

        return tiles;
    }

    /// <summary>Clicks the check box of a tile.</summary>
    /// <param name="index">The tile.</param>
    /// <param name="held">The modifiers held.</param>
    internal void ClickBox(int index, KeyModifiers held)
    {
        var look = Driver.Host.Look;
        var box = ElementRows.CheckBoxBounds(look, ElementRows.TileBounds(look, View, index));
        Click(box.X + (box.Width * Half), box.Y + (box.Height * Half), held);
    }

    /// <summary>Clicks a tile away from its check box.</summary>
    /// <param name="index">The tile.</param>
    /// <param name="held">The modifiers held.</param>
    internal void ClickBody(int index, KeyModifiers held)
    {
        var cell = ElementRows.TileBounds(Driver.Host.Look, View, index);
        Click(cell.Right - Edge, cell.Bottom - Edge, held);
    }

    /// <summary>Presses a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns>Whether the window used it.</returns>
    internal bool Press(Key key, KeyModifiers held) => Driver.Key(key, held);

    /// <summary>Clicks a point with the left button.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    /// <param name="held">The modifiers held.</param>
    private void Click(double x, double y, KeyModifiers held)
    {
        _ = Driver.Down(x, y, held);
        _ = Driver.Up(x, y);
    }
}
