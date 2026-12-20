// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that text reads on the Breeze colours, and that a size that cannot be used falls back.</summary>
public sealed class BreezePalettesTests
{
    /// <summary>The contrast text needs.</summary>
    private const double TextContrast = 4.5;

    /// <summary>Verifies that sizes for text that is not a number, or a scale that is not usable, fall back to the defaults.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task For_UnusableScaleOrText_FallsBack()
    {
        var plain = ControlMetrics.For(1);

        await Assert.That(ControlMetrics.For(1, double.NaN)).IsEqualTo(plain);
        await Assert.That(ControlMetrics.For(0).DisplayScale).IsEqualTo(1);
        await Assert.That(ControlMetrics.For(double.PositiveInfinity, double.PositiveInfinity).DisplayScale).IsEqualTo(1);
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
