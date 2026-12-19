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
    /// <summary>The calm hues of the light schemes, which differ in both hue and lightness.</summary>
    private static readonly uint[] LightAvatarHues = [0xFF3F7CAC, 0xFF2E8B57, 0xFFB5651D, 0xFF8E5CB5, 0xFFC0485A, 0xFF2A9D8F, 0xFF5F6B7A, 0xFF9C7A00];

    /// <summary>The same hues lightened, so they hold their contrast against the dark schemes.</summary>
    private static readonly uint[] DarkAvatarHues = [0xFF6FA3D1, 0xFF5BBF8A, 0xFFE0944F, 0xFFB98FDB, 0xFFE57D8D, 0xFF5CC9BB, 0xFF93A0B2, 0xFFD1AE2E];

    /// <summary>Gets a value indicating whether the scheme is a high contrast one, whose frames and outlines are drawn in the full text colour.</summary>
    public bool IsHighContrast => Window.IsHighContrast;

    /// <summary>Gets the colours the scheme gives icons by tone name, which an app chooses; none by default, so icons are drawn in the control's text colour.</summary>
    public IconTones Tones
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    } = IconTones.None;

    /// <summary>Gets the styles elements of the app name; none by default.</summary>
    public ControlStyles Styles
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    } = ControlStyles.None;

    /// <summary>Gets the accent: the focus decoration of the button set, which KDE uses for focus rings and checked controls.</summary>
    public uint Accent => Button.FocusDecoration;

    /// <summary>Gets the colours an avatar picks from by its name, as ARGB; the scheme's own when it is dark, and never empty.</summary>
    public IReadOnlyList<uint> AvatarHues
    {
        get;
        init => field = value is { Count: > 0 } ? value : throw new ArgumentException("A scheme needs at least one avatar hue.", nameof(value));
    } = IsDark ? DarkAvatarHues : LightAvatarHues;
}
