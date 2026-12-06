// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A scrolled view of rows with one current row, the shape a tree and a table share. Only the rows in view are drawn,
/// so a view of a hundred thousand rows costs what a view of twenty does.
/// </summary>
[DebuggerDisplay("{GetType().Name,nq} {Name}: {RowCount} rows")]
public abstract class RowView : Element
{
    /// <summary>The rows a view shows when none are asked for.</summary>
    private const int DefaultRows = 8;

    /// <summary>Initializes a new instance of the <see cref="RowView"/> class.</summary>
    private protected RowView()
    {
    }

    /// <summary>Gets or sets the number of rows the view asks room for.</summary>
    public int VisibleRows
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultRows;

    /// <summary>Gets the number of rows shown now.</summary>
    internal abstract int RowCount { get; }

    /// <summary>Gets the current row, or -1.</summary>
    internal abstract int CurrentRow { get; }

    /// <summary>Gets or sets how far the rows are scrolled.</summary>
    internal double Scroll { get; set; }

    /// <summary>Gets or sets the row under the pointer, or -1.</summary>
    internal int HoverRow { get; set; } = -1;

    /// <summary>Makes a row current as the user would, and signals.</summary>
    /// <param name="row">The row.</param>
    internal abstract void ChooseRow(int row);

    /// <summary>Opens the current row as the user would with Enter, and signals.</summary>
    internal abstract void ActivateRow();
}
