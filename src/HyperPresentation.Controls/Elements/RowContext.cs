// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Makes a context menu on a list, tree, table or tile view be about one row: the row under a right press becomes the current one
/// before the menu opens, and the keyboard opens the menu beside the current row.
/// </summary>
internal static class RowContext
{
    /// <summary>Makes the row under a right press current, and gives its view the keyboard. Checks and open items stay as they are.</summary>
    /// <param name="host">The host.</param>
    /// <param name="target">The element pressed, which may have no rows.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    internal static void Take(ElementHost host, IElement target, double x, double y)
    {
        var look = host.Look;
        switch (target)
        {
            case TileView tiles:
            {
                tiles.Choose(ElementRows.TileAt(look, tiles, x, y));
                break;
            }

            case IRowView view:
            {
                TakeRow(view, ElementRows.RowAt(look, view, y));
                break;
            }

            case ListView list:
            {
                list.Choose(ListPainter.RowAt(look, list.Bounds, list.Scroll, y));
                break;
            }

            default:
            {
                return;
            }
        }

        host.Focus(target);
    }

    /// <summary>Gets the box of the row a menu opened with the keyboard is about.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element with the keyboard.</param>
    /// <returns>The part of the current row in view, the open tab of a tab view, or the whole element when it has neither.</returns>
    internal static LayoutRect Bounds(ControlLook look, IElement element)
    {
        var row = element switch
        {
            TileView { SelectedIndex: >= 0 } tiles => ElementRows.TileBounds(look, tiles, tiles.SelectedIndex),
            IRowView { CurrentRow: >= 0 } view => RowBox(ElementRows.RowArea(look, view), ElementRows.RowHeight(look, view), view.CurrentRow, view.RowViewState.Scroll),
            ListView { SelectedIndex: >= 0 } list => RowBox(ListPainter.RowArea(look, list.Bounds), look.Metrics.RowHeight, list.SelectedIndex, list.Scroll),
            TabView { ShowTabs: true, SelectedIndex: >= 0 } tabs when tabs.SelectedIndex < tabs.Children.Count => TabStrip.VisibleTabBounds(look, tabs, tabs.SelectedIndex),
            _ => element.Bounds,
        };
        var shown = row.Intersect(element.Bounds);
        return shown is { Width: > 0, Height: > 0 } ? shown : element.Bounds;
    }

    /// <summary>Raises a tab view's context request for its open tab, as the Menu key does.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    internal static void AskForOpenTab(ControlLook look, TabView view)
    {
        if (!view.ShowTabs || view.SelectedPage is not { } page)
        {
            return;
        }

        var tab = TabStrip.VisibleTabBounds(look, view, view.SelectedIndex);
        view.RequestContext(page, view.SelectedIndex, tab.X, tab.Bottom);
    }

    /// <summary>Makes a row current when there is one.</summary>
    /// <param name="view">The view.</param>
    /// <param name="row">The row, or -1.</param>
    private static void TakeRow(IRowView view, int row)
    {
        if (row < 0)
        {
            return;
        }

        view.ChooseRow(row);
    }

    /// <summary>Gets the box of a row.</summary>
    /// <param name="area">The box the rows scroll in.</param>
    /// <param name="height">A row's height.</param>
    /// <param name="row">The row.</param>
    /// <param name="scroll">How far the view is scrolled.</param>
    /// <returns>The box.</returns>
    private static LayoutRect RowBox(in LayoutRect area, double height, int row, double scroll) =>
        new(area.X, area.Y + (row * height) - scroll, area.Width, height);
}
