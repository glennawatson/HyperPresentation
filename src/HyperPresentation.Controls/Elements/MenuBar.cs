// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A row of menu titles across the top of a window, each a <see cref="MenuItem"/> whose children are its menu. Alt or F10 opens
/// the first menu from the keyboard, and the shortcut keys of its items work from anywhere in the window.
/// </summary>
[DebuggerDisplay("MenuBar {Name}: {Children.Count} menus")]
public sealed class MenuBar : Panel
{
    /// <summary>Initializes a new instance of the <see cref="MenuBar"/> class.</summary>
    public MenuBar()
        : base(Orientation.Horizontal)
    {
    }

    /// <summary>Gets or sets whether menu titles flow to another row when the bar is too narrow.</summary>
    public bool Wrap
    {
        get;
        set => SetLayout(ref field, value);
    }
}
