// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Children in rows of a fixed number of columns, filled across then down, as a settings form lays out labels and fields.
/// Each column is as wide as its widest child and the last column takes the room left, so fields line up without any sizing.
/// </summary>
[DebuggerDisplay("Grid {Name}: {Columns} columns, {Children.Count} children")]
public sealed class Grid : Panel
{
    /// <summary>The most columns a grid has; wider layouts read better as rows of groups.</summary>
    internal const int MostColumns = 16;

    /// <summary>The columns a grid has when none are asked for: a label and its field.</summary>
    private const int LabelAndField = 2;

    /// <summary>Initializes a new instance of the <see cref="Grid"/> class.</summary>
    public Grid()
        : base(Orientation.Vertical)
    {
    }

    /// <summary>Gets or sets the number of columns, from one to sixteen.</summary>
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Clamp(value, 1, MostColumns));
    } = LabelAndField;
}
