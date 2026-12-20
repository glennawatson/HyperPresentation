// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Makes each kind of control that scrolls, with more in it than fits.</summary>
internal static class ScrolledElements
{
    /// <summary>The rows, tiles or buttons in each.</summary>
    internal const int Count = 60;

    /// <summary>The side of a tile's picture.</summary>
    private const int TileSide = 40;

    /// <summary>Makes a control.</summary>
    /// <param name="kind">The control's type name.</param>
    /// <returns>The control, which takes all the room of its panel.</returns>
    internal static IElement Make(string kind) => kind switch
    {
        nameof(ListView) => new ListView { Items = Names(), Grow = 1 },
        nameof(Table) => new Table { Columns = ["Name"], Rows = [.. Names().Select(static name => new[] { name })], Grow = 1 },
        nameof(TreeView) => new TreeView { Roots = Nodes(), Grow = 1 },
        nameof(TileView) => new TileView { Tiles = [.. Names().Select(static name => new Tile(name, null))], TileSize = TileSide, Grow = 1 },
        _ => Form(),
    };

    /// <summary>Gets how far a control is scrolled down.</summary>
    /// <param name="element">The control.</param>
    /// <returns>The scroll, in device pixels.</returns>
    internal static double ScrollOf(IElement element) => element switch
    {
        ListView list => list.Scroll,
        IRowView rows => rows.RowViewState.Scroll,
        _ => ((ScrollView)element).Scroll,
    };

    /// <summary>Gets the row or tile chosen.</summary>
    /// <param name="element">The control.</param>
    /// <returns>The row, or -1.</returns>
    internal static int ChosenIn(IElement element) => element switch
    {
        ListView list => list.SelectedIndex,
        Table table => table.SelectedIndex,
        TileView tiles => tiles.SelectedIndex,
        TreeView tree => tree.CurrentRow,
        _ => -1,
    };

    /// <summary>Chooses a row or tile as an app does.</summary>
    /// <param name="element">The control.</param>
    /// <param name="index">The row.</param>
    internal static void Select(IElement element, int index)
    {
        switch (element)
        {
            case ListView list:
            {
                list.SelectedIndex = index;
                break;
            }

            case Table table:
            {
                table.SelectedIndex = index;
                break;
            }

            case TileView tiles:
            {
                tiles.SelectedIndex = index;
                break;
            }

            default:
            {
                var tree = (TreeView)element;
                tree.SelectedNode = tree.Roots[index];
                break;
            }
        }
    }

    /// <summary>Makes a scrolled column of buttons.</summary>
    /// <returns>The view.</returns>
    private static ScrollView Form()
    {
        var form = new ScrollView { Grow = 1 };
        foreach (var name in Names())
        {
            form.Add(new Button { Text = name });
        }

        return form;
    }

    /// <summary>Makes items for a tree.</summary>
    /// <returns>The items.</returns>
    private static TreeNode[] Nodes() => [.. Names().Select(static name => new TreeNode(name))];

    /// <summary>Names the rows.</summary>
    /// <returns>The names.</returns>
    private static string[] Names() => [.. Enumerable.Range(1, Count).Select(static number => $"Row {number}")];
}
