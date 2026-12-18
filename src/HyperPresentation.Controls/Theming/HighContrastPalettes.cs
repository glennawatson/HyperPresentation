// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Theming;

/// <summary>
/// High contrast schemes: black on white, and white on black. Every text colour reads at 7:1 or better against its background, and
/// the focus ring and the selection stand out strongly.
/// </summary>
public static class HighContrastPalettes
{
    /// <summary>Opaque white.</summary>
    private const uint White = 0xFFFFFFFF;

    /// <summary>Opaque black.</summary>
    private const uint Black = 0xFF000000;

    /// <summary>The strong blue of the light scheme's focus ring, links and accent.</summary>
    private const uint StrongBlue = 0xFF0000C8;

    /// <summary>The yellow of the dark scheme's focus ring and selection.</summary>
    private const uint Yellow = 0xFFFFFF00;

    /// <summary>The pale grey a light surface sets apart from white.</summary>
    private const uint PaleGrey = 0xFFE8E8E8;

    /// <summary>The dark grey a dark surface sets apart from black.</summary>
    private const uint DarkGrey = 0xFF1C1C1C;

    /// <summary>The near-black that sets alternate rows apart on the light scheme's black selection.</summary>
    private const uint DarkSelection = 0xFF202020;

    /// <summary>The paler yellow that sets alternate rows apart on the dark scheme's yellow selection.</summary>
    private const uint PaleYellow = 0xFFFFFF80;

    /// <summary>The secondary text of the light scheme.</summary>
    private const uint DarkSecondary = 0xFF303030;

    /// <summary>The secondary text of the dark scheme.</summary>
    private const uint LightSecondary = 0xFFDCDCDC;

    /// <summary>The red of errors on the light scheme.</summary>
    private const uint DeepRed = 0xFF9A0000;

    /// <summary>The brown of warnings on the light scheme.</summary>
    private const uint DeepAmber = 0xFF6B3A00;

    /// <summary>The green of success on the light scheme.</summary>
    private const uint DeepGreen = 0xFF005000;

    /// <summary>The red of errors on the dark scheme.</summary>
    private const uint BrightRed = 0xFFFF8A8A;

    /// <summary>The amber of warnings on the dark scheme.</summary>
    private const uint BrightAmber = 0xFFFFD27A;

    /// <summary>The green of success on the dark scheme.</summary>
    private const uint BrightGreen = 0xFF7CF0A0;

    /// <summary>The link blue of the dark scheme.</summary>
    private const uint BrightBlue = 0xFF9DC3FF;

    /// <summary>Gets black on white.</summary>
    public static ControlPalette Light { get; } = new(
        "HyperPresentation High Contrast",
        false,
        LightSet(White, PaleGrey),
        LightSet(White, PaleGrey),
        LightSet(White, PaleGrey),
        new(Black, DarkSelection, White, LightSecondary, White, White, BrightRed, BrightAmber, BrightGreen, StrongBlue, StrongBlue) { IsHighContrast = true },
        LightSet(White, PaleGrey),
        LightSet(PaleGrey, White),
        LightSet(PaleGrey, White));

    /// <summary>Gets white on black.</summary>
    public static ControlPalette Dark { get; } = new(
        "HyperPresentation High Contrast Dark",
        true,
        DarkSet(Black, DarkGrey),
        DarkSet(Black, DarkGrey),
        DarkSet(Black, DarkGrey),
        new(Yellow, PaleYellow, Black, DarkGrey, Black, Black, DeepRed, DeepAmber, DeepGreen, Yellow, Yellow) { IsHighContrast = true },
        DarkSet(Black, DarkGrey),
        DarkSet(DarkGrey, Black),
        DarkSet(DarkGrey, Black));

    /// <summary>Gets the high contrast scheme of a brightness.</summary>
    /// <param name="dark">Whether the dark scheme is wanted.</param>
    /// <returns>The scheme.</returns>
    public static ControlPalette For(bool dark) => dark ? Dark : Light;

    /// <summary>Makes a colour set of the light scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet LightSet(uint background, uint alternate) =>
        new(background, alternate, Black, DarkSecondary, StrongBlue, StrongBlue, DeepRed, DeepAmber, DeepGreen, StrongBlue, StrongBlue) { IsHighContrast = true };

    /// <summary>Makes a colour set of the dark scheme.</summary>
    /// <param name="background">The normal background.</param>
    /// <param name="alternate">The alternate background.</param>
    /// <returns>The set.</returns>
    private static ColorSet DarkSet(uint background, uint alternate) =>
        new(background, alternate, White, LightSecondary, Yellow, BrightBlue, BrightRed, BrightAmber, BrightGreen, Yellow, Yellow) { IsHighContrast = true };
}
