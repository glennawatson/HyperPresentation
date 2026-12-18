// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives placed glyphs any glyph number and position.</summary>
public sealed class PlacedGlyphFuzzTests
{
    /// <summary>Verifies a placed glyph keeps the very face it was made with and its numbers, and is compared by all four.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyphAndPosition_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        var faces = new BundledFaces();
        var sans = faces.Get(TextFamily.Sans, false, false)!;
        var serif = faces.Get(TextFamily.Serif, false, false)!;
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate).Sample(
            (glyph, x, rise) =>
            {
                _ = cases.Add();
                var placed = new PlacedGlyph(sans, glyph, x, rise);
                var copy = new PlacedGlyph(sans, glyph, x, rise);
                var (font, deconstructedGlyph, deconstructedX, deconstructedRise) = placed;
                return ReferenceEquals(placed.Font, sans) && placed.Glyph == glyph && FuzzFloats.Near(placed.X, x) && FuzzFloats.Near(placed.Rise, rise)
                    && ReferenceEquals(font, sans) && deconstructedGlyph == glyph && FuzzFloats.Near(deconstructedX, x) && FuzzFloats.Near(deconstructedRise, rise)
                    && placed == copy && placed.GetHashCode() == copy.GetHashCode()
                    && placed != placed with { Font = serif } && placed != placed with { Glyph = glyph + 1 }
                    && placed != placed with { X = x + 1 } && placed != placed with { Rise = rise + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
