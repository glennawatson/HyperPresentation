// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>One menu open on the screen: what it shows, where, and the row the pointer or keyboard is on.</summary>
[DebuggerDisplay("OpenMenu: {Source.Name} at {Bounds}")]
public sealed class OpenMenu
{
    /// <summary>Initializes a new instance of the <see cref="OpenMenu"/> class.</summary>
    /// <param name="source">The menu or item whose children the menu shows.</param>
    /// <param name="anchor">Where the menu was requested.</param>
    /// <param name="back">The Back row for a replacement submenu, or null.</param>
    public OpenMenu(IPanel source, in LayoutRect anchor, MenuItem? back)
    {
        Source = source;
        Anchor = anchor;
        Back = back;
    }

    /// <summary>Gets the menu or item whose children the menu shows.</summary>
    public IPanel Source { get; }

    /// <summary>Gets where the menu was requested.</summary>
    public LayoutRect Anchor { get; }

    /// <summary>Gets the Back row for a replacement submenu, or null.</summary>
    public MenuItem? Back { get; }

    /// <summary>Gets the number of children, including any Back row.</summary>
    public int Count => Source.Children.Count + (Back is null ? 0 : 1);

    /// <summary>Gets or sets the popup bounds inside the window.</summary>
    public LayoutRect Bounds { get; set; }

    /// <summary>Gets or sets the total height of the rows.</summary>
    public double Extent { get; set; }

    /// <summary>Gets or sets the vertical scroll offset in pixels.</summary>
    public double Scroll { get; set; }

    /// <summary>Gets or sets the row the pointer or keyboard is on, or -1.</summary>
    public int Highlight { get; set; } = -1;

    /// <summary>Gets or sets the press held on the scroll bar, or null.</summary>
    internal CanvasBarPress? BarPress { get; set; }

    /// <summary>Gets the element at a row, including the Back row when present.</summary>
    /// <param name="row">The row's index.</param>
    /// <returns>The row element.</returns>
    public IElement At(int row)
    {
        if (Back is not { } back)
        {
            return Source.Children[row];
        }

        return row == 0 ? back : Source.Children[row - 1];
    }
}
