// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Keeps every command of a tool bar in reach when the window is narrow: the buttons that do not fit move into a menu at the bar's end,
/// as KDE and Windows tool bars do. Fields and boxes, which a menu cannot hold, always stay on the bar.
/// </summary>
internal static class ElementToolBars
{
    /// <summary>Places a bar's children, or as many as fit before the button that opens the rest.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The bar, which does not wrap.</param>
    /// <param name="content">The area inside its padding.</param>
    internal static void Arrange(ControlLook look, ToolBar bar, in LayoutRect content)
    {
        bar.More = default;
        var spacing = ElementLayout.SpacingOf(look, bar);
        if (Needed(bar, spacing, false) <= content.Width)
        {
            ElementLayout.ArrangeChildren(look, bar, content);
            return;
        }

        // A hint gives up its room before any command leaves the bar.
        var hints = HintWidth(bar);
        if (hints > 0 && Needed(bar, spacing, false) - hints <= content.Width)
        {
            ArrangeWithShorterHints(look, bar, content, hints);
            return;
        }

        ArrangeWithMenu(look, bar, content, spacing);
    }

    /// <summary>Gets whether a child of a bar is on the bar, rather than in its menu.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it shows.</returns>
    internal static bool Shows(ToolBar bar, IElement child) => bar.More.Width <= 0 || child.Bounds.Width > 0;

    /// <summary>Opens the menu of the buttons that did not fit.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bar">The bar.</param>
    internal static void Open(ElementHost host, ToolBar bar)
    {
        if (bar.More.Width <= 0)
        {
            return;
        }

        bar.MoreMenu?.Dispose();
        var menu = new Menu();
        bar.MoreMenu = menu;
        var children = bar.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i].IsVisible && !Shows(bar, children[i]) && ItemFor(host, children[i]) is { } item)
            {
                menu.Add(item);
            }
        }

        ElementMenus.Open(host, menu, bar.More.X, bar.More.Bottom + ElementLayout.ListGap(host.Look));
    }

    /// <summary>Opens the menu with the keyboard.</summary>
    /// <param name="host">The host.</param>
    /// <param name="bar">The bar, which has the keyboard while its menu button shows.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, ToolBar bar, Key key)
    {
        if (key is not (Core.Input.Key.Space or Core.Input.Key.Enter or Core.Input.Key.Down))
        {
            return false;
        }

        Open(host, bar);
        return true;
    }

    /// <summary>Gets the width a bar's children need.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="spacing">The space between children.</param>
    /// <param name="fixedOnly">Whether to count only what cannot go in the menu.</param>
    /// <returns>The width, with the space after each child but the last when all are counted.</returns>
    private static double Needed(ToolBar bar, double spacing, bool fixedOnly)
    {
        var children = bar.Children;
        var width = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible || (fixedOnly && (child is Spacer || IsHint(child) || GoesInMenu(child))))
            {
                continue;
            }

            width += child.ElementState.Desired.Width + spacing;
        }

        return fixedOnly ? width : width - spacing;
    }

    /// <summary>Places as many of a bar's children as fit before the button that opens the rest.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="content">The area inside its padding.</param>
    /// <param name="spacing">The space between children.</param>
    private static void ArrangeWithMenu(ControlLook look, ToolBar bar, in LayoutRect content, double spacing)
    {
        var side = look.Metrics.ControlHeight;
        bar.More = new(Math.Max(content.X, content.Right - side), content.Y + Math.Round((content.Height - side) * Ink.Half), side, side);

        // What cannot go in the menu has its room first, then the buttons from the start of the bar while they fit.
        var room = bar.More.X - content.X - spacing - Needed(bar, spacing, true);
        var children = bar.Children;
        var at = content.X;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            var width = child.ElementState.Desired.Width;
            if (!child.IsVisible || child is Spacer || IsHint(child) || !Fits(children, i, spacing, room))
            {
                // Once one button is in the menu, so are all after it: the bar and then the menu read in the bar's order.
                room = child.IsVisible && GoesInMenu(child) && child is not Separator ? 0 : room;
                child.ElementState.Bounds = default;
                continue;
            }

            PlaceOnBar(look, child, content, at, width);
            at += width + spacing;
            room -= GoesInMenu(child) ? width + spacing : 0;
        }
    }

    /// <summary>Gets whether a child is a hint, which is of less use than any command beside it.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    private static bool IsHint(IElement child) => child is Label { Kind: LabelKind.Hint };

    /// <summary>Gets the width a bar's hints ask for.</summary>
    /// <param name="bar">The bar.</param>
    /// <returns>The width, without the space around them.</returns>
    private static double HintWidth(ToolBar bar)
    {
        var children = bar.Children;
        var width = 0.0;
        for (var i = 0; i < children.Count; i++)
        {
            width += children[i].IsVisible && IsHint(children[i]) ? children[i].ElementState.Desired.Width : 0;
        }

        return width;
    }

    /// <summary>Places every child of a bar, with its hints sharing what room the rest leaves.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="content">The area inside its padding.</param>
    /// <param name="hints">The width the hints ask for.</param>
    private static void ArrangeWithShorterHints(ControlLook look, ToolBar bar, in LayoutRect content, double hints)
    {
        var spacing = ElementLayout.SpacingOf(look, bar);
        var share = Math.Max(0, content.Width - Needed(bar, spacing, false) + hints) / hints;
        var children = bar.Children;
        var at = content.X;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (!child.IsVisible)
            {
                child.ElementState.Bounds = default;
                continue;
            }

            var width = child.ElementState.Desired.Width;
            width = IsHint(child) ? Math.Floor(width * share) : width;
            PlaceOnBar(look, child, content, at, width);
            at += width + spacing;
        }
    }

    /// <summary>Gets whether a child fits on the bar: what cannot go in the menu always does, and a separator only with a button after it.</summary>
    /// <param name="children">The bar's children.</param>
    /// <param name="index">The child.</param>
    /// <param name="spacing">The space between children.</param>
    /// <param name="room">The room left for buttons.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Fits(IReadOnlyList<IElement> children, int index, double spacing, double room)
    {
        var child = children[index];
        var width = child.ElementState.Desired.Width;
        return !GoesInMenu(child) || (width <= room && (child is not Separator || IsFollowed(children, index, room - width - spacing)));
    }

    /// <summary>Places a child on the bar, centred down it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="child">The child.</param>
    /// <param name="content">The bar's area.</param>
    /// <param name="at">Where it starts.</param>
    /// <param name="width">How wide it is.</param>
    private static void PlaceOnBar(ControlLook look, IElement child, in LayoutRect content, double at, double width)
    {
        var height = child is Separator ? content.Height : Math.Min(child.ElementState.Desired.Height, content.Height);
        ElementLayout.Arrange(look, child, new(Math.Round(at), Math.Round(content.Y + ((content.Height - height) * Ink.Half)), width, height));
    }

    /// <summary>Gets whether a button after a separator fits, so a line is not left at the end of the bar.</summary>
    /// <param name="children">The bar's children.</param>
    /// <param name="index">The separator.</param>
    /// <param name="room">The room left after it.</param>
    /// <returns><see langword="true"/> when the next shown child fits, or stays on the bar whatever the room.</returns>
    private static bool IsFollowed(IReadOnlyList<IElement> children, int index, double room)
    {
        for (var i = index + 1; i < children.Count; i++)
        {
            if (children[i] is { IsVisible: true } and not (Separator or Spacer))
            {
                return !GoesInMenu(children[i]) || children[i].ElementState.Desired.Width <= room;
            }
        }

        return false;
    }

    /// <summary>Gets whether a menu can stand in for a child of a bar.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> for buttons and separators.</returns>
    private static bool GoesInMenu(IElement child) => child is ToolButton or Button or MenuButton or Separator;

    /// <summary>Makes the menu item that stands in for a child of a bar.</summary>
    /// <param name="host">The host.</param>
    /// <param name="child">The child.</param>
    /// <returns>The item, or <see langword="null"/> for a child with nothing to choose.</returns>
    private static IElement? ItemFor(ElementHost host, IElement child) => child switch
    {
        ToolButton tool => ItemFor(tool),
        Button button => ItemFor(button),
        MenuButton button => SubmenuFor(host, button),
        Separator => new Separator(),
        _ => null,
    };

    /// <summary>Makes the menu item that stands in for a tool button, ticked while a toggle is on.</summary>
    /// <param name="tool">The button.</param>
    /// <returns>The item.</returns>
    private static MenuItem ItemFor(ToolButton tool)
    {
        var item = new MenuItem { Text = Escaped(tool.SpokenName), IconName = tool.IconName, Icon = tool.Icon, Glyph = tool.Glyph, IsEnabled = tool.IsEnabled };
        item.IsCheckable = tool.IsToggle;
        item.IsChecked = tool.IsChecked;
        return Standing(item, tool.Click);
    }

    /// <summary>Makes the menu item that stands in for a push button.</summary>
    /// <param name="button">The button.</param>
    /// <returns>The item.</returns>
    private static MenuItem ItemFor(Button button)
    {
        var name = Escaped(button.Text.Length > 0 ? button.Text : button.ToolTip);
        return Standing(new() { Text = name, IconName = button.IconName, Glyph = button.Glyph, IsEnabled = button.IsEnabled }, button.Click);
    }

    /// <summary>Makes the submenu that stands in for a menu button, led by its own action when it has one.</summary>
    /// <param name="host">The host.</param>
    /// <param name="button">The button.</param>
    /// <returns>The item.</returns>
    private static MenuItem SubmenuFor(ElementHost host, MenuButton button)
    {
        var name = Escaped(button.Text.Length > 0 ? button.Text : button.ToolTip);
        var item = new MenuItem { Text = name, IconName = button.IconName, Glyph = button.Glyph, IsEnabled = button.IsEnabled };
        if (button.IsSplit)
        {
            item.Add(Standing(new() { Text = name, IconName = button.IconName, Glyph = button.Glyph }, button.Click));
            item.Add(new Separator());
        }

        CopyItems(host, button, item);
        return item;
    }

    /// <summary>Copies the items of a menu, each choosing the item it was copied from.</summary>
    /// <param name="host">The host.</param>
    /// <param name="from">The menu.</param>
    /// <param name="to">The item that takes the copies.</param>
    private static void CopyItems(ElementHost host, IPanel from, MenuItem to)
    {
        var children = from.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (!children[i].IsVisible)
            {
                continue;
            }

            if (children[i] is not MenuItem item)
            {
                to.Add(new Separator());
                continue;
            }

            var copy = new MenuItem
            {
                Text = item.Text,
                Shortcut = ElementMenus.ShortcutOf(host, item),
                IconName = item.IconName,
                Icon = item.Icon,
                Glyph = item.Glyph,
                Swatch = item.Swatch,
                IsCheckable = item.IsCheckable,
                Group = item.Group,
                IsChecked = item.IsChecked,
                IsHeading = item.IsHeading,
                IsSeparator = item.IsSeparator,
                IsEnabled = item.IsEnabled,
            };
            to.Add(Standing(copy, item.Click));
            CopyItems(host, item, copy);
        }
    }

    /// <summary>Makes an item do what it stands in for when it is chosen.</summary>
    /// <param name="item">The item.</param>
    /// <param name="act">What it does.</param>
    /// <returns>The same item, for the menu.</returns>
    private static MenuItem Standing(MenuItem item, Action act)
    {
        // The item owns its signal, so disposing the menu ends the subscription.
        _ = item.Clicked.SubscribeSafe(_ => act());
        return item;
    }

    /// <summary>Writes a label so that an underscore in it is shown, not read as an access key.</summary>
    /// <param name="label">The label.</param>
    /// <returns>The label as a menu item takes it.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string Escaped(string label) => label.Replace("_", "__", StringComparison.Ordinal);
}
