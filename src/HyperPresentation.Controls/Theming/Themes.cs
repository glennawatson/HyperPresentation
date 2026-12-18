// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// Picks a built-in theme: the palette every control in a window is drawn from. A layout names one with its <c>theme</c> member, and
/// an app can pass one in the window's options. Each theme is only a palette, so a control never holds a colour of its own.
/// </summary>
public static class Themes
{
    /// <summary>The ending of a GTK theme name that asks for the dark variant, such as <c>Adwaita:dark</c> or <c>Breeze-Dark</c>.</summary>
    private const string DarkEnding = "dark";

    /// <summary>Gets the palette of a theme.</summary>
    /// <param name="kind">The theme.</param>
    /// <returns>The palette; the desktop's own for <see cref="ThemeKind.System"/>.</returns>
    public static ControlPalette For(ThemeKind kind) => kind switch
    {
        ThemeKind.Dark => SoftPalettes.Dark,
        ThemeKind.HighContrast => HighContrastPalettes.Light,
        ThemeKind.HighContrastDark => HighContrastPalettes.Dark,
        ThemeKind.System => FollowSystem(),
        _ => SoftPalettes.Light,
    };

    /// <summary>
    /// Gets the palette the desktop is set to: the KDE scheme the user chose, where there is one, else the dark or light calm scheme
    /// that the <c>GTK_THEME</c> setting asks for, else the calm light scheme. It reads files and settings only; it calls no native code.
    /// </summary>
    /// <returns>The palette.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlPalette FollowSystem() =>
        FollowSystem(KdeColorScheme.UserGlobalsPath(), Environment.GetEnvironmentVariable("GTK_THEME"));

    /// <summary>Gets the palette a desktop's settings ask for.</summary>
    /// <param name="globalsPath">The path of the KDE <c>kdeglobals</c> file, or empty for none.</param>
    /// <param name="gtkTheme">The <c>GTK_THEME</c> setting, or <see langword="null"/> when unset.</param>
    /// <returns>The KDE scheme the file holds; else the calm dark scheme when the GTK theme names a dark variant; else the calm light scheme.</returns>
    public static ControlPalette FollowSystem(string? globalsPath, string? gtkTheme)
    {
        if (!string.IsNullOrEmpty(globalsPath) && KdeColorScheme.TryReadFile(globalsPath, out var kde))
        {
            return kde;
        }

        return gtkTheme is { Length: > 0 } && gtkTheme.EndsWith(DarkEnding, StringComparison.OrdinalIgnoreCase) ? SoftPalettes.Dark : SoftPalettes.Light;
    }

    /// <summary>Reads a theme's name as a layout or a setting writes it.</summary>
    /// <param name="name">The name, in any casing, such as <c>highContrast</c> or <c>dark</c>.</param>
    /// <param name="kind">The theme, or <see cref="ThemeKind.Light"/> when the name is none.</param>
    /// <returns><see langword="true"/> when the name is a theme's.</returns>
    public static bool TryParse(string? name, out ThemeKind kind)
    {
        // A number is not a name, even when it is the number of a theme.
        // A comma makes a list of names, which Enum.TryParse adds up as flags, and a list is not one theme's name.
        if (name is { Length: > 0 } && char.IsAsciiLetter(name[0]) && !name.Contains(',') && Enum.TryParse(name, true, out kind) && Enum.IsDefined(kind))
        {
            return true;
        }

        kind = ThemeKind.Light;
        return false;
    }
}
