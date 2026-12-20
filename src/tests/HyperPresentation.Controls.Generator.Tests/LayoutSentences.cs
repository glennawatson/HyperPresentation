// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator.Tests;

/// <summary>The sentences the schema and the element reference share about the layout format's own members.</summary>
internal static class LayoutSentences
{
    /// <summary>What a context menu is.</summary>
    internal const string ContextMenu =
        "the items of the menu a right click, the Menu key or Shift+F10 opens on the element: MenuItem and Separator elements. Children with no menu of their own open it too.";

    /// <summary>What a panel's children are.</summary>
    internal const string Children = "The elements inside, in order; see the element's own description for what it expects.";

    /// <summary>What a panel's view bindings do.</summary>
    internal const string Views = "the panel shows a view of each item of a view model collection, or of one view model, picked from the project's layouts by view model type.";

    /// <summary>What a tree of items does.</summary>
    internal const string ItemTree =
        "the tree shows a row for each item of a view model tree, its text and the items under it read through the members named, with the open items and the selected item kept in step.";

    /// <summary>What a list of items does in a view whose rows can be opened.</summary>
    internal const string ItemList =
        "the list shows a row for each item of a view model collection, its text read through the member named, following the collection's changes, "
        + "with the selected item kept in step and a command run with each row opened.";

    /// <summary>What a list of items does in a table.</summary>
    internal const string ItemCells =
        "the table shows a row for each item of a view model collection, with the text of each cell read through the members named, in the columns' order, "
        + "following the collection's changes, with the selected item kept in step and a command run with each row opened.";

    /// <summary>What a list of items does in a tile view.</summary>
    internal const string ItemTiles =
        "the view shows a tile for each item of a view model collection, its caption and picture read through the members named, following the "
        + "collection's changes, with the selected item kept in step and a command run with each tile opened.";

    /// <summary>What a list of items does in a box of choices.</summary>
    internal const string ItemChoices =
        "the box offers each item of a view model collection, its text read through the member named, following the collection's changes, "
        + "with the chosen item kept in step.";

    /// <summary>What an element's own icon is.</summary>
    internal const string IconSource =
        "declares an icon for this element alone, written like an entry of the layout's icons, and shows it as the element's icon. Elements that have an iconName take it.";
}
