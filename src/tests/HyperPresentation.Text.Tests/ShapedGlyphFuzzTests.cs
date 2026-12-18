// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives shaped glyphs any glyph, cluster, advance and offsets.</summary>
public sealed class ShapedGlyphFuzzTests
{
    /// <summary>Verifies a shaped glyph keeps its five values and is compared by all of them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyValues_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate).Sample(
            (glyph, cluster, advance, offsetX, offsetY) =>
            {
                _ = cases.Add();
                var shaped = new ShapedGlyph(glyph, cluster, advance, offsetX, offsetY);
                var copy = new ShapedGlyph(glyph, cluster, advance, offsetX, offsetY);
                var (deconstructedGlyph, deconstructedCluster, deconstructedAdvance, deconstructedX, deconstructedY) = shaped;
                return shaped.Glyph == glyph && shaped.Cluster == cluster && FuzzFloats.Near(shaped.Advance, advance)
                    && FuzzFloats.Near(shaped.OffsetX, offsetX) && FuzzFloats.Near(shaped.OffsetY, offsetY)
                    && deconstructedGlyph == glyph && deconstructedCluster == cluster && FuzzFloats.Near(deconstructedAdvance, advance)
                    && FuzzFloats.Near(deconstructedX, offsetX) && FuzzFloats.Near(deconstructedY, offsetY)
                    && shaped == copy && shaped.GetHashCode() == copy.GetHashCode()
                    && shaped != shaped with { Glyph = glyph + 1 } && shaped != shaped with { Advance = advance + 1 } && shaped != shaped with { OffsetY = offsetY + 1 };
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of shaped glyphs follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyShapedGlyphs_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, FuzzNumbers.Coordinate, static (glyph, cluster, advance, offsetX, offsetY) =>
            new ShapedGlyph(glyph, cluster, advance, offsetX, offsetY)).Equality();

        await Assert.That(new ShapedGlyph(0, 0, 0, 0, 0)).IsEqualTo(default(ShapedGlyph));
    }
}
