// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperCodecs.Imaging;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives glyph ink any colour, with its outlines.</summary>
public sealed class GlyphInkFuzzTests
{
    /// <summary>Verifies the ink keeps the very path it was made with and its colour, and is compared by both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColor_IsKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var path = new ImagePath();
        var other = new ImagePath();
        FuzzNumbers.Mask.Sample(
            color =>
            {
                _ = cases.Add();
                var ink = new GlyphInk(path, color);
                var copy = new GlyphInk(path, color);
                var (outlines, deconstructedColor) = ink;
                return ReferenceEquals(ink.Outlines, path) && ink.Color == color
                    && ReferenceEquals(outlines, path) && deconstructedColor == color
                    && ink == copy && ink.GetHashCode() == copy.GetHashCode()
                    && ink != ink with { Color = color + 1 } && ink != ink with { Outlines = other };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
