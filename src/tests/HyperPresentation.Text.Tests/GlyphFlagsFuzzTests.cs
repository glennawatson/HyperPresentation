// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Numerics;
using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the glyph flags every single flag and every combination of them.</summary>
public sealed class GlyphFlagsFuzzTests
{
    /// <summary>Gets every combination of the flags.</summary>
    private static Gen<GlyphFlags> Combinations { get; } = Gen.Enum<GlyphFlags>().Array[0, FuzzValues.ListLength].Select(static flags =>
    {
        var combined = GlyphFlags.None;
        foreach (var flag in flags)
        {
            combined |= flag;
        }

        return combined;
    });

    /// <summary>Verifies every flag but none is one separate bit, and any combination of flags keeps each flag it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyFlags_AreSeparateBitsThatCombine()
    {
        var cases = new CaseCount();
        Gen.Select(Gen.Enum<GlyphFlags>(), Combinations, Combinations).Sample(
            (flag, first, second) =>
            {
                _ = cases.Add();
                var both = first | second;
                return (flag == GlyphFlags.None ? (int)flag == 0 : BitOperations.IsPow2((int)flag))
                    && (both & first) == first && (both & second) == second && (both & ~first & ~second) == GlyphFlags.None
                    && (flag == GlyphFlags.None || ((both | flag) & flag) == flag);
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a glyph record keeps any combination of flags, and a new record has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyCombination_IsKeptByAGlyphRecord()
    {
        var cases = new CaseCount();
        Combinations.Sample(
            flags =>
            {
                _ = cases.Add();
                var record = new GlyphRecord(0, 0, 0) { Flags = flags };
                return record.Flags == flags && new GlyphRecord(0, 0, 0).Flags == GlyphFlags.None;
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }
}
