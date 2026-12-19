// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Painting;

/// <summary>The edge of a bar that faces the window's content, which a thin line marks.</summary>
public enum BarEdge
{
    /// <summary>No edge: another bar follows, and the two read as one block.</summary>
    None = 0,

    /// <summary>The top edge, as of a status bar.</summary>
    Top = 1,

    /// <summary>The bottom edge, as of a tool bar.</summary>
    Bottom = 2,
}
