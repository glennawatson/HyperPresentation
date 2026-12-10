// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Checks that the old 'kern' table kerns a pair only from a horizontal, plain, format 0 subtable.</summary>
public sealed class LegacyKerningTests
{
    /// <summary>The left glyph of the kerned pair.</summary>
    private const int Left = 5;

    /// <summary>The right glyph of the kerned pair.</summary>
    private const int Right = 6;

    /// <summary>The number of glyphs in a pair.</summary>
    private const int PairLength = 2;

    /// <summary>How much the pair is kerned, in font units.</summary>
    private const int Kerning = -50;

    /// <summary>
    /// Verifies that the pair is kerned only when the subtable is horizontal, holds kerning values rather than minimums, runs along
    /// the line and is format 0.
    /// </summary>
    /// <param name="coverage">The subtable's coverage field.</param>
    /// <param name="expected">The advance of the left glyph afterwards.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0001, Kerning)]
    [Arguments(0x0000, 0)]
    [Arguments(0x0003, 0)]
    [Arguments(0x0005, 0)]
    [Arguments(0x0101, 0)]
    public async Task Apply_KernsOnlyPlainHorizontalPairs(int coverage, int expected)
    {
        var kern = TableAssembler.Assemble(string.Create(CultureInfo.InvariantCulture, $"0 1 0 20 {coverage} 1 6 0 0 {Left} {Right} {Kerning}"));
        using var buffer = new GlyphBuffer(PairLength);
        buffer.Add(new(Left, 0, 0));
        buffer.Add(new(Right, 1, 0));
        buffer.BeginPositions();

        LegacyKerning.Apply(kern, buffer);

        await Assert.That(buffer.Positions[0].XAdvance).IsEqualTo(expected);
    }
}
