// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A scrolled view of rows with one current row, the shape a tree, a table and a tile view share. Only the rows in view are drawn,
/// so a view of a hundred thousand rows costs what a view of twenty does.
/// </summary>
public interface IRowView : IElement
{
    /// <summary>Gets or sets the number of rows the view asks room for.</summary>
    int VisibleRows { get; set; }

    /// <summary>Gets or sets when the scroll bar shows: when the rows overflow, always, or never.</summary>
    ScrollBarVisibility BarVisibility { get; set; }

    /// <summary>Gets or sets how far one notch of the mouse wheel scrolls, in device pixels; 0 for the usual three rows.</summary>
    double ScrollStep { get; set; }

    /// <summary>Gets or sets the shortest the scroll bar's thumb gets, in device pixels; 0 for the theme's handle size.</summary>
    double ThumbSize { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the view scrolls to show a selection the app sets, as it does unless turned off. A view
    /// the user scrolls stays where it is until the selection moves again.
    /// </summary>
    bool FollowsSelection
    {
        get => RowViewState.FollowsSelection;
        set => ElementChanges.Value(this, RowViewState.FollowsSelection, value, static (e, v) => e.RowViewState.FollowsSelection = v);
    }

    /// <summary>Gets the scroll and pointer state every row view keeps.</summary>
    RowViewState RowViewState { get; }

    /// <summary>Gets the number of rows shown now.</summary>
    int RowCount { get; }

    /// <summary>Gets the current row, or -1.</summary>
    int CurrentRow { get; }

    /// <summary>Makes a row current as the user would, and signals.</summary>
    /// <param name="row">The row.</param>
    void ChooseRow(int row);

    /// <summary>Opens the current row as the user would with Enter, and signals.</summary>
    void ActivateRow();
}
