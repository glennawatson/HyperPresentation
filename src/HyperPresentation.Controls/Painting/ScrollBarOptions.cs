// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Painting;

/// <summary>How one scrolled element wants its scroll bar drawn; the default is the usual bar that shows when it is needed.</summary>
/// <param name="Visibility">When the bar shows.</param>
/// <param name="ThumbSize">The shortest the thumb gets, in device pixels, or 0 for the theme's handle size.</param>
[DebuggerDisplay("ScrollBarOptions: {Visibility}, thumb {ThumbSize}")]
public readonly record struct ScrollBarOptions(ScrollBarVisibility Visibility, double ThumbSize)
{
    /// <summary>Gets whether a bar shows for content of a share of the element's size.</summary>
    /// <param name="length">How much of the whole the view shows, as a share; 1 or more when everything fits.</param>
    /// <returns><see langword="true"/> when the bar is drawn.</returns>
    public bool Shows(double length) => Visibility switch
    {
        ScrollBarVisibility.Always => true,
        ScrollBarVisibility.Hidden => false,
        _ => length < 1,
    };
}
