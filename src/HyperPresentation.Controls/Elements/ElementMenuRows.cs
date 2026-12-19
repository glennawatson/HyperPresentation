// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Elements;

/// <summary>Works out what the rows of a menu show: each item's row, and the columns the whole menu keeps before its labels.</summary>
internal static class ElementMenuRows
{
    /// <summary>Gets the columns a menu needs: one for checks when an item is an option, one for icons when an item has one.</summary>
    /// <param name="source">The menu.</param>
    /// <returns>The columns.</returns>
    internal static MenuColumns ColumnsOf(IPanel source)
    {
        var columns = MenuColumns.None;
        var children = source.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (children[i] is not MenuItem { IsVisible: true, IsSeparator: false, IsHeading: false } item)
            {
                continue;
            }

            columns |= IsOption(item) ? MenuColumns.Checks : MenuColumns.None;
            columns |= item.Swatch != 0 || item.Icon is not null || item.IconName.Length > 0 || item.Glyph != GlyphKind.None ? MenuColumns.Icons : MenuColumns.None;
        }

        return columns;
    }

    /// <summary>Gets what an item's row shows.</summary>
    /// <param name="host">The host.</param>
    /// <param name="item">The item.</param>
    /// <param name="columns">The columns of its menu.</param>
    /// <returns>The row.</returns>
    internal static MenuRow RowOf(ElementHost host, MenuItem item, MenuColumns columns) =>
        new(item.Access.Shown, ElementMenus.ShortcutOf(host, item), IsOption(item), item.HasSubmenu)
        {
            Glyph = item.Glyph,
            Icon = item.Icon,
            IconName = item.IconName,
            Swatch = item.Swatch,
            IsRadio = item.Group.Length > 0,
            IsHeading = item.IsHeading,
            Columns = columns,
            AccessKeyAt = !host.AccessKeysShown || item.Access.Index < 0 ? null : item.Access.Index,
        };

    /// <summary>Gets whether an item is an option that is on or off.</summary>
    /// <param name="item">The item.</param>
    /// <returns><see langword="true"/> for a checkable item or one of a set of choices.</returns>
    private static bool IsOption(MenuItem item) => item.IsCheckable || item.Group.Length > 0;
}
