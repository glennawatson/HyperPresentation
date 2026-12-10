// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>Which element interface the element generator implements for a control.</summary>
public enum ElementShape
{
    /// <summary>A plain element: <see cref="IElement"/>.</summary>
    Plain = 0,

    /// <summary>A panel of children: <see cref="IPanel"/>.</summary>
    Children = 1,

    /// <summary>A scrolled view of rows: <see cref="IRowView"/>.</summary>
    Rows = 2,
}
