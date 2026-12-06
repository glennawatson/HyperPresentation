// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>One menu open on the screen: what it shows, where, and the row the pointer or keyboard is on.</summary>
[DebuggerDisplay("OpenMenu: {Source.Name} at {Bounds}")]
internal sealed class OpenMenu
{
    /// <summary>Initializes a new instance of the <see cref="OpenMenu"/> class.</summary>
    /// <param name="source">The menu or item whose children the menu shows.</param>
    /// <param name="bounds">Where the menu is.</param>
    internal OpenMenu(Panel source, in LayoutRect bounds)
    {
        Source = source;
        Bounds = bounds;
    }

    /// <summary>Gets the menu or item whose children the menu shows.</summary>
    internal Panel Source { get; }

    /// <summary>Gets where the menu is.</summary>
    internal LayoutRect Bounds { get; }

    /// <summary>Gets or sets the row the pointer or keyboard is on, or -1.</summary>
    internal int Highlight { get; set; } = -1;
}
