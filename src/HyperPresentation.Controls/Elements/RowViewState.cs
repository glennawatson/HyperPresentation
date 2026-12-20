// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The state every row view keeps: the rows it asks room for, how far it is scrolled, and the row under the pointer.</summary>
[DebuggerDisplay("RowViewState: {VisibleRows} rows, scrolled {Scroll}")]
public sealed class RowViewState
{
    /// <summary>The rows a view shows when none are asked for.</summary>
    private const int StartingRows = 8;

    /// <summary>Gets the rows a view shows when none are asked for.</summary>
    public static int DefaultRows => StartingRows;

    /// <summary>Gets or sets the number of rows the view asks room for.</summary>
    public int VisibleRows { get; set; } = DefaultRows;

    /// <summary>Gets or sets when the scroll bar shows.</summary>
    public ScrollBarVisibility BarVisibility { get; set; }

    /// <summary>Gets or sets how far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows.</summary>
    public double ScrollStep { get; set; }

    /// <summary>Gets or sets the shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size.</summary>
    public double ThumbSize { get; set; }

    /// <summary>Gets or sets a value indicating whether the view scrolls to show a selection the app sets; the user's own choices are in view already.</summary>
    public bool FollowsSelection { get; set; } = true;

    /// <summary>Gets or sets how far the rows are scrolled.</summary>
    public double Scroll { get; set; }

    /// <summary>Gets or sets the row under the pointer, or -1.</summary>
    public int HoverRow { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether the app moved the selection since the view was last drawn.</summary>
    internal bool SelectionMoved { get; set; }
}
