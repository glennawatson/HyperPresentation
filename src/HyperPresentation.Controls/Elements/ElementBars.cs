// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The rules shared by the bars of a window: menu bars, tool bars and status bars. Every button on a bar is flat until it is pointed
/// at, as desktop tool bars draw them, and bars stacked in a column dock against their neighbours with no gap between them.
/// </summary>
internal static class ElementBars
{
    /// <summary>Gets whether an element is a bar of a window.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> for a menu bar, a tool bar or a status bar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsBar(IElement element) => element is MenuBar or ToolBar or StatusBar;

    /// <summary>Gets whether a control stands on a tool bar or status bar, directly or inside the rows and panels on it.</summary>
    /// <param name="element">The control.</param>
    /// <returns><see langword="true"/> when the nearest surface under it is a bar.</returns>
    internal static bool IsOnBar(IElement element)
    {
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is ToolBar or StatusBar)
            {
                return true;
            }

            // These put a surface of their own between the control and the bar.
            if (at is TabPage or Dialog or Popover or Card or Group)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Gets whether a notice runs across a whole window or pane, and so is a band with no frame: nothing around it has padding.</summary>
    /// <param name="info">The notice.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool IsBand(InfoBar info)
    {
        for (var at = info.Parent; at is not null; at = at.Parent)
        {
            if (at is TabPage or SplitView or DockPanel)
            {
                return true;
            }

            if (at is not Column { Padding: double.NaN or <= 0 })
            {
                return false;
            }
        }

        return info.Parent is not null;
    }

    /// <summary>Gets the edge of a bar that faces the window's content: the top of a status bar, the foot of the last of a stack of bars.</summary>
    /// <param name="bar">The bar.</param>
    /// <returns>The edge, or none for a bar with another bar under it, which read as one block.</returns>
    internal static BarEdge EdgeOf(IElement bar)
    {
        if (bar is StatusBar)
        {
            return BarEdge.Top;
        }

        if (bar.Parent is not IPanel panel)
        {
            return BarEdge.Bottom;
        }

        if (panel is SwitchView view)
        {
            // The bars beside it in the switch are not shown, so what follows the switch is what follows the bar.
            return EdgeOf(view);
        }

        return NextShown(panel, bar) is MenuBar or ToolBar or SwitchView { ShownChild: ToolBar } ? BarEdge.None : BarEdge.Bottom;
    }

    /// <summary>Gets whether a view of rows fills a pane of the window, whose edges and dividers already frame it.</summary>
    /// <param name="element">The view.</param>
    /// <returns><see langword="true"/> when a split view, dock panel or unpadded tab page is the nearest surface around it.</returns>
    internal static bool IsDocked(IElement element)
    {
        for (var at = element.Parent; at is not null; at = at.Parent)
        {
            if (at is SplitView or DockPanel or TabView { Padding: <= 0 })
            {
                return true;
            }

            if (at is TabView or Dialog or Popover or Card or Group)
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>Gets the flat state of a control whose frame would only repeat the edge of what it stands on.</summary>
    /// <param name="element">The control.</param>
    /// <returns><see cref="ControlState.Flat"/>, or no state.</returns>
    internal static ControlState FlatState(IElement element)
    {
        var flat = element switch
        {
            Button or MenuButton => IsOnBar(element),
            ListView or IRowView => IsDocked(element),
            _ => false,
        };
        return flat ? ControlState.Flat : ControlState.None;
    }

    /// <summary>Gets the gap between two neighbours of a panel: none beside a bar docked in a column, unless the panel asks for a spacing.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="spacing">The panel's spacing.</param>
    /// <param name="before">The earlier child.</param>
    /// <param name="after">The later child.</param>
    /// <returns>The gap.</returns>
    internal static double GapBetween(IPanel panel, double spacing, IElement before, IElement after)
    {
        var docked = double.IsNaN(panel.Spacing) && panel.Orientation == Orientation.Vertical && (Docks(before) || Docks(after));
        return docked ? 0 : spacing;
    }

    /// <summary>Gets the space between the children of a panel that asks for none of its own: tight on the bars, the look's spacing elsewhere.</summary>
    /// <param name="look">The look.</param>
    /// <param name="panel">The panel.</param>
    /// <returns>The space.</returns>
    internal static double DefaultSpacing(ControlLook look, IPanel panel) => panel switch
    {
        MenuBar => 0,
        ToolBar or StatusBar => look.Metrics.Spacing >> 1,
        _ => look.Metrics.Spacing,
    };

    /// <summary>Gets the next child of a panel that takes room.</summary>
    /// <param name="panel">The panel.</param>
    /// <param name="child">The child before it.</param>
    /// <returns>The next child, or <see langword="null"/> for the last.</returns>
    private static IElement? NextShown(IPanel panel, IElement child)
    {
        var passed = false;
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (passed && children[i].IsVisible && children[i] is not SwitchView { ShownChild: null })
            {
                return children[i];
            }

            passed |= children[i] == child;
        }

        return null;
    }

    /// <summary>Gets whether a child of a column stands against its neighbours.</summary>
    /// <param name="element">The child.</param>
    /// <returns><see langword="true"/> for a bar, a switch between bars, and a notice across the window.</returns>
    private static bool Docks(IElement element) => element switch
    {
        InfoBar info => IsBand(info),
        SwitchView view => view.ShownChild is not { } shown || IsBar(shown),
        _ => IsBar(element),
    };
}
