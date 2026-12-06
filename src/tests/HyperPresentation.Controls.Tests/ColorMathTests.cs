// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks colour mixing and contrast.</summary>
public sealed class ColorMathTests
{
    /// <summary>The contrast of black on white.</summary>
    private const double MostContrast = 21;

    /// <summary>The tolerance of a contrast ratio.</summary>
    private const double Tolerance = 0.01;

    /// <summary>The contrast text needs.</summary>
    private const double TextContrast = 4.5;

    /// <summary>The amount that mixes two colours evenly.</summary>
    private const double Halfway = 0.5;

    /// <summary>Verifies that black on white has the largest contrast.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Contrast_BlackOnWhite_IsTwentyOne() =>
        await Assert.That(ColorMath.Contrast(0xFF000000, 0xFFFFFFFF)).IsEqualTo(MostContrast).Within(Tolerance);

    /// <summary>Verifies that mixing halfway lands between the channels, alpha included.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Mix_Halfway_IsBetween() =>
        await Assert.That(ColorMath.Mix(0x00000000, 0xFFFFFFFF, Halfway)).IsEqualTo(0x80808080U);

    /// <summary>Verifies that a colour too faint on a background is replaced by black or white.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Readable_FaintColour_IsReplaced()
    {
        await Assert.That(ColorMath.Readable(0xFFEEEEEE, 0xFFFFFFFF, TextContrast)).IsEqualTo(0xFF000000U);
        await Assert.That(ColorMath.Readable(0xFF202020, 0xFFFFFFFF, TextContrast)).IsEqualTo(0xFF202020U);
    }

    /// <summary>Verifies that every Breeze text colour reads on its own background.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Breeze_TextReadsOnEverySurface()
    {
        foreach (var palette in new[] { BreezePalettes.Light, BreezePalettes.Dark })
        {
            foreach (var set in new[] { palette.Window, palette.Button, palette.View, palette.Tooltip, palette.Header })
            {
                await Assert.That(ColorMath.Contrast(set.Foreground, set.Background)).IsGreaterThanOrEqualTo(TextContrast);
            }
        }
    }
}
