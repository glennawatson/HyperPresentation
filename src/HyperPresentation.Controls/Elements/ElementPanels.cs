// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, places and drives the panels with parts of their own: expanders, grids and split views.</summary>
public static class ElementPanels
{
    /// <summary>The panes of a split view, which is all it measures.</summary>
    private const int SplitPanes = 2;

    /// <summary>How far an arrow key moves a divider, as a share of the room.</summary>
    private const double KeyStep = 0.05;

    /// <summary>Gets whether a panel's children are shown: all but a closed expander's.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns><see langword="true"/> when the children show.</returns>
    public static bool IsOpen(IPanel panel) => panel is not (Expander { IsExpanded: false } or MenuButton);

    /// <summary>Gets whether a child of an open panel shows: all do, but a navigation view shows only its list and the page chosen, a switch view one child, and a tool bar what fits.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when the child shows.</returns>
    public static bool Shows(IPanel panel, IElement child) => panel switch
    {
        NavigationView navigation => navigation.Shows(child),
        Carousel carousel => carousel.Shows(child),
        SwitchView view => view.ShownChild == child,
        ToolBar bar => ElementToolBars.Shows(bar, child),
        _ => true,
    };

    /// <summary>Measures a panel kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The size, or <see langword="null"/> for a panel that is not kept here.</returns>
    public static ControlSize? Measure(ControlLook look, IPanel panel) => panel switch
    {
        Expander expander => MeasureExpander(look, expander),
        DialogButtons buttons => MeasureButtons(look, buttons),
        MenuButton button => MenuButtonPainter.Measure(look, button.Text, !ButtonFace.Of(look, button.IconName, button.Glyph).IsEmpty, ElementBars.IsOnBar(button)),
        Grid grid => MeasureGrid(look, grid),
        DockPanel dock => ElementDocking.Measure(look, dock),
        NavigationView navigation => ElementNavigation.Measure(look, navigation),
        Carousel carousel => ElementCarousels.Measure(look, carousel),
        SplitView split => MeasureSplit(look, split),
        ColorEditor editor => ElementColorEditors.Measure(look, editor),
        InfoBar info => ElementInfoBars.Measure(look, info),
        SwitchView view => MeasureSwitch(look, view),
        _ => null,
    };

    /// <summary>Places a panel kept here and its children.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="bounds">The panel's box.</param>
    /// <returns><see langword="true"/> when the panel is kept here.</returns>
    public static bool Arrange(ControlLook look, IPanel panel, in LayoutRect bounds)
    {
        switch (panel)
        {
            case Expander expander:
            {
                ArrangeExpander(look, expander, bounds);
                return true;
            }

            case Grid grid:
            {
                ArrangeGrid(look, grid, bounds);
                return true;
            }

            case SplitView split:
            {
                ArrangeSplit(look, split, bounds);
                return true;
            }

            case DockPanel dock:
            {
                ElementDocking.Arrange(look, dock, bounds);
                return true;
            }

            case NavigationView navigation:
            {
                ElementNavigation.Arrange(look, navigation, bounds);
                return true;
            }

            case Carousel carousel:
            {
                ElementCarousels.Arrange(look, carousel, bounds);
                return true;
            }

            case DialogButtons buttons:
            {
                ArrangeButtons(look, buttons, bounds);
                return true;
            }

            case ColorEditor editor:
            {
                ElementColorEditors.Arrange(look, editor, bounds);
                return true;
            }

            case InfoBar info:
            {
                ElementInfoBars.Arrange(look, info, bounds);
                return true;
            }

            default:
            {
                return ArrangeShown(look, panel, bounds);
            }
        }
    }

    /// <summary>Gets the part of a panel the panel itself takes the pointer on: an expander's heading, a split view's divider or a notice's close button.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The part, or an empty box.</returns>
    public static LayoutRect HandleOf(ControlLook look, IElement element) => element switch
    {
        Expander expander => ExpanderPainter.HeaderBounds(look, expander.Bounds),
        SplitView split => split.Divider,
        Carousel carousel => ElementCarousels.StripOf(look, carousel),
        InfoBar { IsClosable: true } info => InfoBarPainter.CloseBounds(look, info.Bounds),
        ToolBar bar => bar.More,
        _ => default,
    };

    /// <summary>Moves a held divider to the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="split">The split view.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    public static void Drag(ControlLook look, SplitView split, double x, double y)
    {
        var content = ElementLayout.ContentOf(look, split, split.Bounds);
        var thickness = DividerPainter.Thickness(look);
        var room = (split.IsStacked ? content.Height : content.Width) - thickness;
        if (room <= 0)
        {
            return;
        }

        var offset = (split.IsStacked ? y - content.Y : x - content.X) - (thickness * Ink.Half);
        split.Move(offset / room);
    }

    /// <summary>Lets a panel kept here use a key.</summary>
    /// <param name="element">The element the keyboard is on.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(IElement element, Key key) => element switch
    {
        Expander expander => ExpanderKey(expander, key),
        SplitView split => SplitKey(split, key),
        Carousel carousel => ElementCarousels.Key(carousel, key),
        _ => false,
    };

    /// <summary>Opens a menu button's menu under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="button">The button.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static void OpenMenu(ElementHost host, MenuButton button) =>
        ElementMenus.Open(host, button, button.Bounds.X, button.Bounds.Bottom + ElementLayout.ListGap(host.Look));

    /// <summary>Acts on a click on a menu button: a split button's main part does its action, anywhere else opens the menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="button">The button.</param>
    /// <param name="x">The click's x.</param>
    public static void Click(ElementHost host, MenuButton button, double x)
    {
        if (button.IsSplit && x < MenuButtonPainter.ArrowBounds(host.Look, button.Bounds).X)
        {
            button.Click();
            return;
        }

        OpenMenu(host, button);
    }

    /// <summary>Handles a key on a menu button: Down and Alt+Down open the menu; Space and Enter do a split button's action, or open the menu.</summary>
    /// <param name="host">The host.</param>
    /// <param name="button">The button.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool MenuKey(ElementHost host, MenuButton button, Key key)
    {
        var press = key is Core.Input.Key.Space or Core.Input.Key.Enter;
        if (press && button.IsSplit)
        {
            button.Click();
            return true;
        }

        if (!press && key != Core.Input.Key.Down)
        {
            return false;
        }

        OpenMenu(host, button);
        return true;
    }

    /// <summary>Handles a key on an expander: Space and Enter turn it over, Left closes it and Right opens it.</summary>
    /// <param name="expander">The expander.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool ExpanderKey(Expander expander, Key key)
    {
        switch (key)
        {
            case Core.Input.Key.Space or Core.Input.Key.Enter:
            {
                expander.Toggle();
                return true;
            }

            case Core.Input.Key.Left or Core.Input.Key.Right:
            {
                expander.Expand(key == Core.Input.Key.Right);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Handles a key on a split view: the arrows move the divider a step, Home and End to the ends.</summary>
    /// <param name="split">The split view.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool SplitKey(SplitView split, Key key)
    {
        var position = key switch
        {
            Core.Input.Key.Left or Core.Input.Key.Up => split.Position - KeyStep,
            Core.Input.Key.Right or Core.Input.Key.Down => split.Position + KeyStep,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => 1,
            _ => double.NaN,
        };

        if (double.IsNaN(position))
        {
            return false;
        }

        split.Move(position);
        return true;
    }

    /// <summary>Measures a dialog's buttons, giving each the width of the widest.</summary>
    /// <param name="look">The look.</param>
    /// <param name="buttons">The buttons.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureButtons(ControlLook look, DialogButtons buttons)
    {
        _ = ElementLayout.MeasurePanel(look, buttons);
        var children = buttons.Children;
        var widest = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            widest = children[i] is Button { IsVisible: true } button && double.IsNaN(button.Width) ? Math.Max(widest, button.ElementState.Desired.Width) : widest;
        }

        var width = 0.0;
        var height = 0.0;
        var shown = 0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                continue;
            }

            child.ElementState.Desired = child is Button && double.IsNaN(child.Width) ? child.ElementState.Desired with { Width = widest } : child.ElementState.Desired;
            width += child.ElementState.Desired.Width;
            height = Math.Max(height, child.ElementState.Desired.Height);
            shown++;
        }

        var edge = ElementLayout.PaddingOf(look, buttons);
        return new(width + (Math.Max(0, shown - 1) * ElementLayout.SpacingOf(look, buttons)) + edge + edge, height + edge + edge);
    }

    /// <summary>Puts the default buttons where the platform has them, then places the row at the right.</summary>
    /// <param name="look">The look.</param>
    /// <param name="buttons">The buttons.</param>
    /// <param name="bounds">The row's box.</param>
    private static void ArrangeButtons(ControlLook look, DialogButtons buttons, in LayoutRect bounds)
    {
        if (buttons.Order == DialogButtonOrder.AffirmativeLast)
        {
            DefaultsLast(buttons);
        }
        else
        {
            DefaultsFirst(buttons);
        }

        var content = ElementLayout.ContentOf(look, buttons, bounds);
        var edge = ElementLayout.PaddingOf(look, buttons);
        var used = Math.Min(content.Width, buttons.ElementState.Desired.Width - edge - edge);
        ElementLayout.ArrangeChildren(look, buttons, content with { X = content.Right - used, Width = used });
    }

    /// <summary>Moves the default buttons to the start, keeping the order of the rest.</summary>
    /// <param name="buttons">The buttons.</param>
    private static void DefaultsFirst(DialogButtons buttons)
    {
        var children = buttons.Children;
        var target = 0;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is not Button { IsDefault: true } button)
            {
                continue;
            }

            Panels.MoveChild(buttons, button, target);
            target++;
        }
    }

    /// <summary>Moves the default buttons to the end, keeping the order of the rest.</summary>
    /// <param name="buttons">The buttons.</param>
    private static void DefaultsLast(DialogButtons buttons)
    {
        var children = buttons.Children;
        var target = children.Count - 1;
        for (var i = children.Count - 1; i >= 0; i--)
        {
            if (children[i] is not Button { IsDefault: true } button)
            {
                continue;
            }

            Panels.MoveChild(buttons, button, target);
            target--;
        }
    }

    /// <summary>Places a panel that shows only some of its children: a tool bar what fits, and a switch view one child.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <param name="bounds">The panel's box.</param>
    /// <returns><see langword="true"/> when the panel is one of them.</returns>
    private static bool ArrangeShown(ControlLook look, IPanel panel, in LayoutRect bounds)
    {
        switch (panel)
        {
            case ToolBar { Wrap: false } bar:
            {
                ElementToolBars.Arrange(look, bar, ElementLayout.ContentOf(look, bar, bounds));
                return true;
            }

            case SwitchView view:
            {
                ArrangeSwitch(look, view, bounds);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Measures a switch view: the child it shows, or nothing.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureSwitch(ControlLook look, SwitchView view)
    {
        if (view.ShownChild is not { } child)
        {
            return default;
        }

        var edge = ElementLayout.PaddingOf(look, view);
        var size = ElementLayout.Measure(look, child);
        return new(size.Width + edge + edge, size.Height + edge + edge);
    }

    /// <summary>Gives a switch view's whole box to the child it shows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="view">The view.</param>
    /// <param name="bounds">The view's box.</param>
    private static void ArrangeSwitch(ControlLook look, SwitchView view, in LayoutRect bounds)
    {
        Hide(view, 0);
        if (view.ShownChild is { } child)
        {
            ElementLayout.Arrange(look, child, ElementLayout.ContentOf(look, view, bounds));
        }
    }

    /// <summary>Measures an expander: its heading, and its children under it when open.</summary>
    /// <param name="look">The look.</param>
    /// <param name="expander">The expander.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureExpander(ControlLook look, Expander expander)
    {
        var header = ExpanderPainter.Measure(look, expander.Header);
        if (!expander.IsExpanded)
        {
            return header;
        }

        var content = ElementLayout.MeasurePanel(look, expander);
        var indent = ExpanderPainter.Indent(look);
        return new(Math.Max(header.Width, indent + content.Width), header.Height + ElementLayout.SpacingOf(look, expander) + content.Height);
    }

    /// <summary>Places an expander's children under its heading, lined up with the heading's text, or hides them when it is closed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="expander">The expander.</param>
    /// <param name="bounds">The expander's box.</param>
    private static void ArrangeExpander(ControlLook look, Expander expander, in LayoutRect bounds)
    {
        if (!expander.IsExpanded)
        {
            Hide(expander, 0);
            return;
        }

        var indent = ExpanderPainter.Indent(look);
        var top = ExpanderPainter.HeaderBounds(look, bounds).Bottom + ElementLayout.SpacingOf(look, expander);
        var content = new LayoutRect(bounds.X + indent, top, Math.Max(0, bounds.Width - indent), Math.Max(0, bounds.Bottom - top));
        ElementLayout.ArrangeChildren(look, expander, ElementLayout.ContentOf(look, expander, content));
    }

    /// <summary>Measures a grid: its children, then its columns and rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureGrid(ControlLook look, Grid grid)
    {
        var children = grid.Children;
        for (var i = 0; i < children.Count; i++)
        {
            _ = ElementLayout.Measure(look, children[i]);
        }

        Span<double> widths = stackalloc double[Grid.MostColumns];
        var height = ColumnsAndHeight(look, grid, widths);
        var width = (ColumnGap(look, grid) * (grid.Columns - 1)) + Sum(widths[..grid.Columns]);
        var edge = ElementLayout.PaddingOf(look, grid);
        return new(width + edge + edge, height + edge + edge);
    }

    /// <summary>Places a grid's children row by row; the last column takes the room left.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid.</param>
    /// <param name="bounds">The grid's box.</param>
    private static void ArrangeGrid(ControlLook look, Grid grid, in LayoutRect bounds)
    {
        var content = ElementLayout.ContentOf(look, grid, bounds);
        var columns = grid.Columns;
        var gap = ColumnGap(look, grid);
        var spacing = ElementLayout.SpacingOf(look, grid);
        Span<double> widths = stackalloc double[Grid.MostColumns];
        var height = ColumnsAndHeight(look, grid, widths);
        SpreadColumns(grid, widths, content.Width, gap);
        var uniformRow = grid.IsUniform ? UniformRow(look, grid, content.Height, height) : 0;
        var children = grid.Children;
        var x = content.X;
        var y = content.Y;
        var column = 0;
        var rowHeight = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                child.ElementState.Bounds = default;
                continue;
            }

            if (column == 0)
            {
                rowHeight = grid.IsUniform ? uniformRow : RowHeight(grid, i);
                x = content.X;
            }

            var cell = new LayoutRect(Math.Round(x), Math.Round(y), Math.Round(widths[column]), rowHeight);
            if (grid.IsUniform)
            {
                FillCell(look, child, cell);
            }
            else
            {
                PlaceCell(look, child, cell);
            }

            x += widths[column] + gap;
            column++;
            if (column < columns)
            {
                continue;
            }

            column = 0;
            y += rowHeight + spacing;
        }
    }

    /// <summary>Finds each column's width, the widest child in it, and the height of all the rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid, its children measured.</param>
    /// <param name="widths">Takes the widths.</param>
    /// <returns>The rows' height with the spacing between them.</returns>
    private static double ColumnsAndHeight(ControlLook look, Grid grid, Span<double> widths)
    {
        if (grid.IsUniform)
        {
            return UniformColumnsAndHeight(look, grid, widths);
        }

        var children = grid.Children;
        var columns = grid.Columns;
        var height = 0.0;
        var rowHeight = 0.0;
        var column = 0;
        var rows = 0;
        for (var i = 0; i < children.Count; i++)
        {
            if (!children[i].IsVisible)
            {
                continue;
            }

            var size = children[i].ElementState.Desired;
            widths[column] = Math.Max(widths[column], size.Width);
            rowHeight = Math.Max(rowHeight, size.Height);
            column++;
            if (column < columns)
            {
                continue;
            }

            height += rowHeight;
            rows++;
            rowHeight = 0;
            column = 0;
        }

        if (column > 0)
        {
            height += rowHeight;
            rows++;
        }

        return height + (Math.Max(0, rows - 1) * ElementLayout.SpacingOf(look, grid));
    }

    /// <summary>Gives every column of a uniform grid the widest child's width, and finds the height of its rows, each the tallest child's.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid, its children measured.</param>
    /// <param name="widths">Takes the widths.</param>
    /// <returns>The rows' height with the spacing between them.</returns>
    private static double UniformColumnsAndHeight(ControlLook look, Grid grid, Span<double> widths)
    {
        var children = grid.Children;
        var widest = 0.0;
        var tallest = 0.0;
        var shown = 0;
        for (var i = 0; i < children.Count; i++)
        {
            if (!children[i].IsVisible)
            {
                continue;
            }

            var size = children[i].ElementState.Desired;
            widest = Math.Max(widest, size.Width);
            tallest = Math.Max(tallest, size.Height);
            shown++;
        }

        widths[..grid.Columns].Fill(widest);
        var rows = RowsOf(grid, shown);
        return (rows * tallest) + (Math.Max(0, rows - 1) * ElementLayout.SpacingOf(look, grid));
    }

    /// <summary>Gets the height of each row of a uniform grid: an even share of the room, and never less than its tallest child.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid, its children measured.</param>
    /// <param name="room">The height the grid has for its rows.</param>
    /// <param name="needed">The height its rows need, with the spacing between them.</param>
    /// <returns>The height.</returns>
    private static double UniformRow(ControlLook look, Grid grid, double room, double needed)
    {
        var shown = 0;
        var children = grid.Children;
        for (var i = 0; i < children.Count; i++)
        {
            shown += children[i].IsVisible ? 1 : 0;
        }

        var rows = RowsOf(grid, shown);
        if (rows == 0)
        {
            return 0;
        }

        var gaps = (rows - 1) * ElementLayout.SpacingOf(look, grid);
        return Math.Round(Math.Max(needed - gaps, Math.Max(0, room - gaps)) / rows);
    }

    /// <summary>Gets how many rows a grid's shown children fill.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="shown">How many children are shown.</param>
    /// <returns>The rows.</returns>
    private static int RowsOf(Grid grid, int shown) => (shown + grid.Columns - 1) / grid.Columns;

    /// <summary>Gives the room left across a grid to its columns: the last column takes it, or a uniform grid shares it evenly.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="widths">The columns' widths, which take the room.</param>
    /// <param name="room">The width the grid has for its columns.</param>
    /// <param name="gap">The gap between columns.</param>
    private static void SpreadColumns(Grid grid, Span<double> widths, double room, double gap)
    {
        var last = grid.Columns - 1;
        if (!grid.IsUniform)
        {
            widths[last] = Math.Max(widths[last], room - Sum(widths[..last]) - (gap * last));
            return;
        }

        widths[..grid.Columns].Fill(Math.Max(widths[0], Math.Floor((room - (gap * last)) / grid.Columns)));
    }

    /// <summary>Gets the height of the row that starts at a child: its tallest shown child.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="start">The row's first child.</param>
    /// <returns>The height.</returns>
    private static double RowHeight(Grid grid, int start)
    {
        var children = grid.Children;
        var height = 0.0;
        var taken = 0;
        for (var i = start; i < children.Count && taken < grid.Columns; i++)
        {
            if (!children[i].IsVisible)
            {
                continue;
            }

            height = Math.Max(height, children[i].ElementState.Desired.Height);
            taken++;
        }

        return height;
    }

    /// <summary>
    /// Places a child in its cell: fields and panels fill the cell's width, others keep their own. A short child is centred on the
    /// row's first line, so a label lines up with the first line of a tall field beside it.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The child.</param>
    /// <param name="cell">The cell.</param>
    private static void PlaceCell(ControlLook look, IElement child, in LayoutRect cell)
    {
        var size = child.ElementState.Desired;
        var fills = double.IsNaN(child.Width) && (child is IPanel || ElementLayout.StretchesAcross(child));
        var width = fills ? cell.Width : Math.Min(size.Width, cell.Width);
        var height = child is IPanel && double.IsNaN(child.Height) ? cell.Height : Math.Min(size.Height, cell.Height);
        var band = Math.Max(height, Math.Min(cell.Height, look.Metrics.ControlHeight));
        ElementLayout.Arrange(look, child, new(cell.X, Math.Round(cell.Y + ((band - height) * Ink.Half)), width, height));
    }

    /// <summary>Places a child in a uniform grid's cell: it fills the cell, unless it has its own width or height.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The child.</param>
    /// <param name="cell">The cell.</param>
    private static void FillCell(ControlLook look, IElement child, in LayoutRect cell)
    {
        var width = double.IsNaN(child.Width) ? cell.Width : Math.Min(child.Width, cell.Width);
        var height = double.IsNaN(child.Height) ? cell.Height : Math.Min(child.Height, cell.Height);
        ElementLayout.Arrange(look, child, cell with { Width = width, Height = height });
    }

    /// <summary>Measures a split view: its two panes and the divider between them.</summary>
    /// <param name="look">The look.</param>
    /// <param name="split">The split view.</param>
    /// <returns>The size.</returns>
    private static ControlSize MeasureSplit(ControlLook look, SplitView split)
    {
        var along = 0.0;
        var across = 0.0;
        var panes = 0;
        var children = split.Children;
        for (var i = 0; i < children.Count; i++)
        {
            var size = ElementLayout.Measure(look, children[i]);
            if (!children[i].IsVisible || panes == SplitPanes)
            {
                continue;
            }

            along += split.IsStacked ? size.Height : size.Width;
            across = Math.Max(across, split.IsStacked ? size.Width : size.Height);
            panes++;
        }

        along += panes > 1 ? DividerPainter.Thickness(look) : 0;
        var edge = ElementLayout.PaddingOf(look, split);
        return split.IsStacked ? new(across + edge + edge, along + edge + edge) : new(along + edge + edge, across + edge + edge);
    }

    /// <summary>Places a split view's two panes either side of the divider; each keeps at least a button's width while there is room.</summary>
    /// <param name="look">The look.</param>
    /// <param name="split">The split view.</param>
    /// <param name="bounds">The split view's box.</param>
    private static void ArrangeSplit(ControlLook look, SplitView split, in LayoutRect bounds)
    {
        var content = ElementLayout.ContentOf(look, split, bounds);
        var first = Pane(split, 0);
        var second = first < 0 ? -1 : Pane(split, first + 1);
        Hide(split, second < 0 ? first + 1 : second + 1);
        split.Divider = default;
        if (second < 0)
        {
            if (first >= 0)
            {
                ElementLayout.Arrange(look, split.Children[first], content);
            }

            return;
        }

        var thickness = DividerPainter.Thickness(look);
        var room = Math.Max(0, (split.IsStacked ? content.Height : content.Width) - thickness);
        var least = Math.Min(room * Ink.Half, look.Metrics.ButtonMinWidth);
        var lead = Math.Round(Math.Clamp(room * split.Position, least, room - least));
        LayoutRect before;
        LayoutRect after;
        if (split.IsStacked)
        {
            before = content with { Height = lead };
            split.Divider = new(content.X, content.Y + lead, content.Width, thickness);
            after = new(content.X, split.Divider.Bottom, content.Width, room - lead);
        }
        else
        {
            before = content with { Width = lead };
            split.Divider = new(content.X + lead, content.Y, thickness, content.Height);
            after = new(split.Divider.Right, content.Y, room - lead, content.Height);
        }

        ElementLayout.Arrange(look, split.Children[first], before);
        ElementLayout.Arrange(look, split.Children[second], after);
    }

    /// <summary>Finds the next shown child from an index.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="from">Where to start.</param>
    /// <returns>The child's index, or -1.</returns>
    private static int Pane(SplitView panel, int from)
    {
        var children = panel.Children;
        for (var i = from; i < children.Count; i++)
        {
            if (children[i].IsVisible)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Takes the children from an index on out of the layout.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="from">The first child to hide.</param>
    private static void Hide(IPanel panel, int from)
    {
        var children = panel.Children;
        for (var i = Math.Max(0, from); i < children.Count; i++)
        {
            children[i].ElementState.Bounds = default;
        }
    }

    /// <summary>Gets the gap between a grid's columns: twice the gap between its rows, so labels stand apart from their fields.</summary>
    /// <param name="look">The look.</param>
    /// <param name="grid">The grid.</param>
    /// <returns>The gap.</returns>
    private static double ColumnGap(ControlLook look, Grid grid)
    {
        var spacing = ElementLayout.SpacingOf(look, grid);
        return spacing + spacing;
    }

    /// <summary>Adds up widths.</summary>
    /// <param name="widths">The widths.</param>
    /// <returns>The sum.</returns>
    private static double Sum(ReadOnlySpan<double> widths)
    {
        var sum = 0.0;
        for (var i = 0; i < widths.Length; i++)
        {
            sum += widths[i];
        }

        return sum;
    }
}
