// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// The Breeze colour schemes KDE Plasma ships, Breeze Light and Breeze Dark. They are what a control is painted with when the
/// desktop gives no scheme of its own, on Windows and macOS as well as on a Linux desktop without KDE.
/// </summary>
public static class BreezePalettes
{
    /// <summary>The Breeze blue: the focus ring, the accent and the selection.</summary>
    private const uint Blue = 0xFF3DAEE9;

    /// <summary>The pale blue behind a pressed control in the light scheme.</summary>
    private const uint PaleBlue = 0xFFA3D4FA;

    /// <summary>The deep blue behind a pressed control in the dark scheme.</summary>
    private const uint DeepBlue = 0xFF1E5774;

    /// <summary>The red of errors and destructive actions.</summary>
    private const uint Red = 0xFFDA4453;

    /// <summary>The orange of warnings.</summary>
    private const uint Orange = 0xFFF67400;

    /// <summary>The green of success.</summary>
    private const uint Green = 0xFF27AE60;

    /// <summary>The dark text of the light scheme.</summary>
    private const uint Ink = 0xFF232629;

    /// <summary>The secondary text of the light scheme.</summary>
    private const uint Slate = 0xFF707D8A;

    /// <summary>The light text of the dark scheme.</summary>
    private const uint Paper = 0xFFFCFCFC;

    /// <summary>The secondary text of the dark scheme.</summary>
    private const uint Mist = 0xFFA1A9B1;

    /// <summary>The link colour of the light scheme.</summary>
    private const uint LightLink = 0xFF2980B9;

    /// <summary>The link colour of the dark scheme.</summary>
    private const uint DarkLink = 0xFF1D99F3;

    /// <summary>Gets Breeze Light.</summary>
    public static ControlPalette Light { get; } = new(
        "Breeze Light",
        false,
        LightSet(0xFFEFF0F1, 0xFFE3E5E7),
        LightSet(0xFFFCFCFC, PaleBlue),
        LightSet(0xFFFFFFFF, 0xFFF7F7F7),
        new(Blue, PaleBlue, 0xFFFFFFFF, Slate, 0xFFFFFFFF, 0xFFFDBC4B, Red, Orange, Green, Blue, Blue),
        LightSet(0xFFF7F7F7, 0xFFEFF0F1),
        LightSet(0xFFDEE0E2, 0xFFEFF0F1),
        DarkSet(0xFF2A2E32, DeepBlue));

    /// <summary>Gets Breeze Dark.</summary>
    public static ControlPalette Dark { get; } = new(
        "Breeze Dark",
        true,
        DarkSet(0xFF202326, 0xFF292C30),
        DarkSet(0xFF292C30, DeepBlue),
        DarkSet(0xFF141618, 0xFF1D1F22),
        new(Blue, DeepBlue, Paper, Mist, Paper, 0xFFFDBC4B, Red, Orange, Green, Blue, Blue),
        DarkSet(0xFF292C30, 0xFF202326),
        DarkSet(0xFF292C30, 0xFF202326),
        DarkSet(0xFF2A2E32, DeepBlue));

    /// <summary>Gets the Breeze scheme of a brightness.</summary>
    /// <param name="dark">Whether the dark scheme is wanted.</param>
    /// <returns>The scheme.</returns>
    public static ControlPalette For(bool dark) => dark ? Dark : Light;

    /// <summary>Makes a colour set of the light scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet LightSet(uint background, uint alternate) =>
        new(background, alternate, Ink, Slate, Blue, LightLink, Red, Orange, Green, Blue, Blue);

    /// <summary>Makes a colour set of the dark scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet DarkSet(uint background, uint alternate) =>
        new(background, alternate, Paper, Mist, Blue, DarkLink, Red, Orange, Green, Blue, Blue);
}
