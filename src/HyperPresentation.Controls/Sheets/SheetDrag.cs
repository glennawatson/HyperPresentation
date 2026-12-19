// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Sheets;

/// <summary>What a drag on a sheet view moves.</summary>
public enum SheetDrag
{
    /// <summary>Nothing is dragged.</summary>
    None = 0,

    /// <summary>The scroll bar down the view.</summary>
    Down = 1,

    /// <summary>The scroll bar across the view.</summary>
    Across = 2,

    /// <summary>The sheets, by a grab.</summary>
    Sheets = 3,

    /// <summary>The end of a span chosen over the sheets, such as selected text or an area to zoom to.</summary>
    Choose = 4,

    /// <summary>The sheets, by the middle button or with Space held, whatever the main button does; letting go where it was pressed is no click.</summary>
    Grab = 5,
}
