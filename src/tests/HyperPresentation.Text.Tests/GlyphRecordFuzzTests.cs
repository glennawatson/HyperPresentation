// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives glyph records any glyph, cluster, code point and settings.</summary>
public sealed class GlyphRecordFuzzTests
{
    /// <summary>Verifies a new record keeps its three numbers and starts in the global feature with nothing else set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyNumbers_AreKeptAndEverythingElseStartsPlain()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (glyph, cluster, codePoint) =>
            {
                _ = cases.Add();
                var record = new GlyphRecord(glyph, cluster, codePoint);
                var (deconstructedGlyph, deconstructedCluster, deconstructedCodePoint) = record;
                return record.Glyph == glyph && record.Cluster == cluster && record.CodePoint == codePoint
                    && deconstructedGlyph == glyph && deconstructedCluster == cluster && deconstructedCodePoint == codePoint
                    && record.Mask == ShapeMasks.Global && record.GlyphClass == 0 && record.Flags == GlyphFlags.None
                    && record.LigatureId == 0 && record.LigatureComponent == 0 && record.LigatureComponents == 0 && record.Syllable == 0;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies every setting is kept, is part of the record's equality, and is not shared with a copy made before it was set.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySettings_AreKeptAndComparedByValue()
    {
        var cases = new CaseCount();
        Gen.Select(FuzzNumbers.Mask, FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number).Sample(
            (mask, glyphClass, id, component, components, syllable) =>
            {
                _ = cases.Add();
                var plain = new GlyphRecord(1, 1, 1);
                var set = plain;
                set.Mask = mask;
                set.GlyphClass = glyphClass;
                set.LigatureId = id;
                set.LigatureComponent = component;
                set.LigatureComponents = components;
                set.Syllable = syllable;
                var copy = set;
                copy.Syllable = syllable + 1;
                return set.Mask == mask && set.GlyphClass == glyphClass && set.LigatureId == id
                    && set.LigatureComponent == component && set.LigatureComponents == components && set.Syllable == syllable
                    && plain.Syllable == 0 && copy.Syllable == syllable + 1 && copy != set;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies the equality of records follows the rules of equality.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyRecords_FollowTheRulesOfEquality()
    {
        Gen.Select(FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Number, FuzzNumbers.Mask, static (glyph, cluster, codePoint, mask) =>
            new GlyphRecord(glyph, cluster, codePoint) { Mask = mask }).Equality();

        await Assert.That(new GlyphRecord(0, 0, 0)).IsEqualTo(new(0, 0, 0));
    }
}
