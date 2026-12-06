// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// HyperPresentation's own calm schemes, the default look: quiet neutral surfaces, low-contrast outlines that show shape without drawing
/// the eye, a muted blue accent, and text that keeps full contrast. They suit people who find busy, sharp interfaces tiring, and
/// every text colour still reads at 4.5:1 or better. KDE's Breeze schemes stay available in <see cref="BreezePalettes"/>.
/// </summary>
public static class SoftPalettes
{
    /// <summary>The muted blue of the light scheme: focus, accent and selection.</summary>
    private const uint LightAccent = 0xFF3F6FB5;

    /// <summary>The paler blue the light scheme lights a control under the pointer with.</summary>
    private const uint LightHover = 0xFF8FAEDB;

    /// <summary>The muted blue of the dark scheme.</summary>
    private const uint DarkAccent = 0xFF7AA2E3;

    /// <summary>The dimmer blue the dark scheme lights a control under the pointer with.</summary>
    private const uint DarkHover = 0xFF55759F;

    /// <summary>The warm red of errors and destructive actions.</summary>
    private const uint Red = 0xFFC2474F;

    /// <summary>The amber of warnings.</summary>
    private const uint Amber = 0xFFB7791F;

    /// <summary>The green of success.</summary>
    private const uint Green = 0xFF2F855A;

    /// <summary>The soft black text of the light scheme.</summary>
    private const uint Ink = 0xFF22262B;

    /// <summary>The secondary text of the light scheme.</summary>
    private const uint LightQuiet = 0xFF5F6670;

    /// <summary>The soft white text of the dark scheme.</summary>
    private const uint Paper = 0xFFE4E7EB;

    /// <summary>The secondary text of the dark scheme.</summary>
    private const uint DarkQuiet = 0xFFA2A9B2;

    /// <summary>Gets the calm light scheme.</summary>
    public static ControlPalette Light { get; } = new(
        "HyperPresentation Soft Light",
        false,
        LightSet(0xFFF4F5F7, 0xFFECEEF1),
        LightSet(0xFFFFFFFF, 0xFFE6ECF5),
        LightSet(0xFFFFFFFF, 0xFFF7F8FA),
        new(LightAccent, 0xFFDCE6F4, 0xFFFFFFFF, 0xFFE3E9F2, 0xFFFFFFFF, 0xFFFFFFFF, Red, Amber, Green, LightAccent, LightHover),
        LightSet(0xFFFBFBFC, 0xFFF4F5F7),
        LightSet(0xFFECEEF1, 0xFFF4F5F7),
        DarkSet(0xFF2A2D32, 0xFF33373D));

    /// <summary>Gets the calm dark scheme.</summary>
    public static ControlPalette Dark { get; } = new(
        "HyperPresentation Soft Dark",
        true,
        DarkSet(0xFF1D1F23, 0xFF23262A),
        DarkSet(0xFF2A2D32, 0xFF2F3A4B),
        DarkSet(0xFF17191C, 0xFF1C1E22),
        new(DarkAccent, 0xFF2F3A4B, 0xFF111318, 0xFF2A2D32, 0xFF111318, 0xFF111318, Red, Amber, Green, DarkAccent, DarkHover),
        DarkSet(0xFF2A2D32, 0xFF23262A),
        DarkSet(0xFF23262A, 0xFF1D1F23),
        LightSet(0xFFECEEF1, 0xFFF4F5F7));

    /// <summary>Gets the calm scheme of a brightness.</summary>
    /// <param name="dark">Whether the dark scheme is wanted.</param>
    /// <returns>The scheme.</returns>
    public static ControlPalette For(bool dark) => dark ? Dark : Light;

    /// <summary>Makes a colour set of the light scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet LightSet(uint background, uint alternate) =>
        new(background, alternate, Ink, LightQuiet, LightAccent, LightAccent, Red, Amber, Green, LightAccent, LightHover);

    /// <summary>Makes a colour set of the dark scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet DarkSet(uint background, uint alternate) =>
        new(background, alternate, Paper, DarkQuiet, DarkAccent, DarkAccent, Red, Amber, Green, DarkAccent, DarkHover);
}
