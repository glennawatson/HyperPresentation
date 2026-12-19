// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>A pane of a <see cref="SplitView"/>.</summary>
public enum SplitPane
{
    /// <summary>Neither pane.</summary>
    None = 0,

    /// <summary>The pane before the divider.</summary>
    First = 1,

    /// <summary>The pane after the divider.</summary>
    Second = 2,
}
