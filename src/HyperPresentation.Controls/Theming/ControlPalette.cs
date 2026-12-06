// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// A whole colour scheme in the shape KDE gives one: a colour set for each kind of surface. Controls take the set of the
/// surface they stand on, so a scheme read from the desktop paints buttons, lists, menus and tool tips the way the rest of
/// the desktop does.
/// </summary>
/// <param name="Name">The scheme's display name.</param>
/// <param name="IsDark">Whether the scheme is dark.</param>
/// <param name="Window">Window backgrounds, labels and frames.</param>
/// <param name="Button">Buttons, combo boxes, check boxes and sliders.</param>
/// <param name="View">Text fields, lists and other content views.</param>
/// <param name="Selection">Selected items, and the fill of checked controls.</param>
/// <param name="Tooltip">Tool tips.</param>
/// <param name="Header">Tool bars, title bars and the tab strip.</param>
/// <param name="Complementary">Surfaces that stand out against the window, such as an on-screen notice.</param>
[DebuggerDisplay("ControlPalette: {Name}")]
public sealed record ControlPalette(
    string Name,
    bool IsDark,
    ColorSet Window,
    ColorSet Button,
    ColorSet View,
    ColorSet Selection,
    ColorSet Tooltip,
    ColorSet Header,
    ColorSet Complementary)
{
    /// <summary>Gets the accent: the focus decoration of the button set, which KDE uses for focus rings and checked controls.</summary>
    public uint Accent => Button.FocusDecoration;
}
