// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A row of tool buttons and other controls across a window, on the header colours.</summary>
[DebuggerDisplay("ToolBar {Name}: {Children.Count} children")]
public sealed class ToolBar : Panel
{
    /// <summary>Initializes a new instance of the <see cref="ToolBar"/> class.</summary>
    public ToolBar()
        : base(Orientation.Horizontal)
    {
    }

    /// <summary>Gets or sets whether commands flow to another row when the bar is too narrow.</summary>
    public bool Wrap
    {
        get;
        set => SetLayout(ref field, value);
    }
}
