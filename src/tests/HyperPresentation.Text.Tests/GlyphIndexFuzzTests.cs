// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Gives the glyph index check any index and any number of glyphs.</summary>
public sealed class GlyphIndexFuzzTests
{
    /// <summary>The most glyphs in the run.</summary>
    private const int MostGlyphs = 8;

    /// <summary>Verifies an index passes when it names a glyph of the run, and is refused with the documented exception when it does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyIndex_IsAcceptedOnlyInsideTheRun()
    {
        var cases = new CaseCount();
        var table = LayoutHarness.Table("1 0 1 { 1 cov:5 3 }");
        Gen.Select(Gen.Int[0, MostGlyphs], FuzzValues.Int).Sample(
            (count, index) =>
            {
                _ = cases.Add();
                using var buffer = new GlyphBuffer(count);
                for (var i = 0; i < count; i++)
                {
                    buffer.Add(new(i, i, i));
                }

                var run = new LayoutEngine(table, LayoutHarness.NoDefinitions, buffer, false, false);
                try
                {
                    GlyphIndex.ThrowIfOutside(run, index);
                    return (uint)index < (uint)count;
                }
                catch (ArgumentOutOfRangeException)
                {
                    return (uint)index >= (uint)count;
                }
            },
            iter: FuzzCounts.Iterations);

        await cases.AssertRanAsync();
    }

    /// <summary>Verifies a missing run is refused with the documented exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThrowIfOutside_MissingRun_IsRefused() =>
        await Assert.That(static () => GlyphIndex.ThrowIfOutside(null!, 0)).Throws<ArgumentNullException>();
}
