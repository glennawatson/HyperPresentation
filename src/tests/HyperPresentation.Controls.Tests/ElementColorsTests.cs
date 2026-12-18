// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks how hex codes of colours are written and read.</summary>
public sealed class ElementColorsTests
{
    /// <summary>Verifies a code of six digits reads as a solid colour, with or without the hash and the spaces round it.</summary>
    /// <param name="text">The code.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("#3D6FB6")]
    [Arguments("3d6fb6")]
    [Arguments("  #3d6Fb6 ")]
    public async Task TryParseHex_SixDigits_IsSolid(string text)
    {
        var read = ElementColors.TryParseHex(text, out var argb, out var hasAlpha);

        using (Assert.Multiple())
        {
            await Assert.That(read).IsTrue();
            await Assert.That(argb).IsEqualTo(0xFF3D6FB6U);
            await Assert.That(hasAlpha).IsFalse();
        }
    }

    /// <summary>Verifies a code of eight digits keeps its alpha.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryParseHex_EightDigits_KeepsTheAlpha()
    {
        var read = ElementColors.TryParseHex("#803D6FB6", out var argb, out var hasAlpha);

        using (Assert.Multiple())
        {
            await Assert.That(read).IsTrue();
            await Assert.That(argb).IsEqualTo(0x803D6FB6U);
            await Assert.That(hasAlpha).IsTrue();
        }
    }

    /// <summary>Verifies text that is not a whole code is refused.</summary>
    /// <param name="text">The text.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("")]
    [Arguments("#")]
    [Arguments("#12345")]
    [Arguments("#1234567")]
    [Arguments("#123456789")]
    [Arguments("#12345G")]
    [Arguments("#-12345")]
    [Arguments("#1 3456")]
    [Arguments("##3D6FB6")]
    public async Task TryParseHex_NotACode_IsRefused(string text)
    {
        var read = ElementColors.TryParseHex(text, out var argb, out var hasAlpha);

        using (Assert.Multiple())
        {
            await Assert.That(read).IsFalse();
            await Assert.That(argb).IsEqualTo(0U);
            await Assert.That(hasAlpha).IsFalse();
        }
    }

    /// <summary>Verifies the alpha is written first when asked for, and left out otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hex_WithAlpha_WritesTheAlphaFirst()
    {
        using (Assert.Multiple())
        {
            await Assert.That(ElementColors.Hex(0x803D6FB6, true)).IsEqualTo("#803D6FB6");
            await Assert.That(ElementColors.Hex(0x803D6FB6, false)).IsEqualTo("#3D6FB6");
        }
    }
}
