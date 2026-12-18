// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Children in rows of a fixed number of columns, filled across then down, as a settings form lays out labels and fields.
/// Each column is as wide as its widest child and the last column takes the room left, so fields line up without any sizing.
/// </summary>
[DebuggerDisplay("Grid {Name}: {Columns} columns, {Children.Count} children")]
public sealed partial class Grid : IGenerated, IPanel
{
    /// <summary>The most columns a grid has.</summary>
    private const int ColumnLimit = 16;

    /// <summary>The columns a grid has when none are asked for: a label and its field.</summary>
    private const int LabelAndField = 2;

    /// <summary>Gets the most columns a grid has; wider layouts read better as rows of groups.</summary>
    public static int MostColumns => ColumnLimit;

    /// <summary>Gets or sets the number of columns, from one to sixteen.</summary>
    [Range(1, ColumnLimit)]
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Clamp(value, 1, MostColumns));
    } = LabelAndField;

    /// <summary>
    /// Gets or sets a value indicating whether every cell is the same size, as a uniform grid of tiles or buttons: each column as wide as
    /// the widest child and each row as tall as the tallest, sharing any room left evenly. Otherwise each column fits its widest child,
    /// each row its tallest, and the last column takes the room left, as a form of labels and fields does.
    /// </summary>
    public bool IsUniform
    {
        get;
        set => SetLayout(ref field, value);
    }
}
