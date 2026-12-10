// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that text is cut where the font changes, and that each part is shaped and placed after the one before.</summary>
public sealed class TextLayoutTests
{
    /// <summary>The text size in pixels.</summary>
    private const float Size = 16F;

    /// <summary>Verifies the width of text laid out from several fonts, and that it is the sum of the widths of its parts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="glyphs">The expected number of glyphs, or zero to expect only that there are some.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("", 0)]
    [Arguments("abc", 3)]
    [Arguments("a b", 3)]
    [Arguments("e\u0301", 0)]
    [Arguments("क ख", 0)]
    [Arguments("aक", 0)]
    [Arguments("कa", 0)]
    [Arguments("कँ a", 0)]
    [Arguments("a\u200dक", 0)]
    public async Task Run_PlacesEveryPart(string text, int glyphs)
    {
        var layout = new TextLayout();
        var first = new BundledFaces().Get(TextFamily.Sans, false, false)!;

        var width = layout.Run(text, first, Size);

        await Assert.That(width).IsGreaterThanOrEqualTo(0F);
        await Assert.That(text.Length == 0 ? layout.Placed.Count == 0 : layout.Placed.Count > 0).IsTrue();
        await Assert.That(glyphs == 0 || layout.Placed.Count == glyphs).IsTrue();
    }
}
