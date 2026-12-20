// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a list shows.</summary>
/// <param name="Items">The rows' text.</param>
/// <param name="Selected">The chosen row, or -1.</param>
/// <param name="Hovered">The row under the pointer, or -1.</param>
/// <param name="Scroll">How far the rows are scrolled up, in device pixels.</param>
[DebuggerDisplay("ListContent: {Items.Count} rows")]
public readonly record struct ListContent(IReadOnlyList<string> Items, int Selected, int Hovered, double Scroll)
{
    /// <summary>Gets the rows' text; a default value, or one made with none, has no rows.</summary>
    public IReadOnlyList<string> Items
    {
        // A default value never runs the initializer, so the field can hold null whatever its type says.
        get => field ?? [];
        init;
    } = Items;

    /// <summary>Gets how the scroll bar is drawn; by default it shows when the rows overflow.</summary>
    public ScrollBarOptions Bars { get; init; }

    /// <summary>Gets whether the scroll bar is pointed at or held.</summary>
    public ControlState BarState { get; init; }

    /// <summary>Gets the rows that are checked, or <see langword="null"/> for a list without check boxes.</summary>
    public IReadOnlySet<int>? Checked { get; init; }
}
